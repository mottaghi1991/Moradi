using AutoMapper;
using Infrastructure.Legacy.Mapper;
using Infrastructure.Persistence;
using Domain.Delivery;
using DrMoradi.MiddleWare;
using IOC;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using PersonalSite.MiddleWare;
using Serilog;
using System.Reflection;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using System.Xml.Linq;
using Mapper = Infrastructure.Legacy.Mapper.Mapper;
using WebOptimizer;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("App_Data/payment.local.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();
RegisterServices(builder.Services);

#region SeriLog
var con = new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true, reloadOnChange: true).Build();
Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(con).CreateLogger();
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));
#endregion

#region AutoMapper
var config = new MapperConfiguration(cfg =>
{
    cfg.AddProfile<Mapper>();
});
IMapper mapper = config.CreateMapper();
builder.Services.AddSingleton(mapper);
#endregion

#region Context
builder.Services.AddDbContext<MyContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("Connect"));
});

#endregion



builder.Services.AddHttpClient();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(
        new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys"))
    )
    .SetApplicationName(Assembly.GetExecutingAssembly().GetName().Name);


builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});



builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new DrMoradi.Files.UploadedFileModelBinderProvider());
    options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.BindingSourceMetadataProvider(typeof(Application.Files.IUploadedFile), Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.FormFile));
    options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.BindingSourceMetadataProvider(typeof(List<Application.Files.IUploadedFile>), Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.FormFile));
    options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.SuppressChildValidationMetadataProvider(typeof(Application.Files.IUploadedFile)));
    options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.SuppressChildValidationMetadataProvider(typeof(List<Application.Files.IUploadedFile>)));
}).AddRazorRuntimeCompilation();

builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    option.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    option.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.HttpOnly = true;
    //options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.IsEssential = true;
    //options.Cookie.Domain = ".drmoradi-diet.com";
    options.LoginPath = "/Smslogin";
    options.LogoutPath = "/Logout";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    if(builder.Environment.IsDevelopment())
    {
        options.Cookie.SecurePolicy = CookieSecurePolicy.None;
        options.Cookie.Domain = null;
    }
    else
    {
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.Domain = ".drmoradi-diet.com";
    }
});

builder.Services.AddSingleton<HtmlEncoder>(HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.All, }));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<AloPeykSettings>(
    builder.Configuration.GetSection("AloPeyk").Get<AloPeykSettings>());
builder.Services.AddWebOptimizer(pipeline =>
{
    pipeline.AddCssBundle("/bundles/site-bundle.css",
        "css/swiper.css",
        "myfile/dist/css/custom-style.css",
        "common/sweetalert/sweetalert2.min.css",
        "css/maincss.css",
        "css/bootstrap5.3.0.css",
        "css/vazir-font.css");
    pipeline.AddJavaScriptBundle("/bundles/site-bundle.js",
        "MyFile/dist/js/JQuery.js",
        "js/bootstrap5.3.0.js",
        "js/swipper.js",
        "Common/SweetAlert/sweetalert2.min.js",
        "js/mainjs.js",
        "js/shop/shoporder.js");
});


var app = builder.Build();



var keysFolderPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys");

try
{
    if (!Directory.Exists(keysFolderPath))
    {
        Directory.CreateDirectory(keysFolderPath);
        app.Logger.LogWarning("Keys folder did not exist, created: {Path}", keysFolderPath);
    }
    else
    {
        app.Logger.LogInformation("Keys folder exists: {Path}", keysFolderPath);
    }

    // لیست فایل‌های کلید
    var keyFiles = Directory.GetFiles(keysFolderPath, "key-*.xml");
    if (keyFiles.Length == 0)
    {
        app.Logger.LogWarning("No key files found in keys folder.");
    }
    else
    {
        foreach (var file in keyFiles)
        {
            try
            {
                var xml = XDocument.Load(file);
                var idAttr = xml.Root?.Attribute("id")?.Value ?? "(no id)";
                var creationDate = xml.Root?.Attribute("creationDate")?.Value ?? "(no date)";
                app.Logger.LogInformation("Key file: {File}, ID: {ID}, Created: {Date}", Path.GetFileName(file), idAttr, creationDate);
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Error reading key file {File}", file);
            }
        }
    }

    // تست نوشتن
    var testFile = Path.Combine(keysFolderPath, "write_test.txt");
    File.WriteAllText(testFile, "test");
    if (File.Exists(testFile))
    {
        app.Logger.LogInformation("Write permission OK - test file created successfully.");
        File.Delete(testFile);
    }
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Error checking keys folder {Path}", keysFolderPath);
}

//app.UseTraceMiddleware();
app.Use(async (context, next) =>
{
    using (app.Logger.BeginScope(new Dictionary<string, object>
    {
        ["RequestId"] = context.TraceIdentifier
    }))
    {
        await next();
    }
});

app.UseExceptionHandler("/Error");

app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    var path = response.StatusCode switch
    {
        404 => "/NotFound",
        _ => null
    };
    if (path != null)
    {
        context.HttpContext.Response.Redirect(path);
    }
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseSession();
app.UseHttpsRedirection();
app.UseResponseCompression();
app.Use(async (context, next) =>
{
    context.Response.Headers["Referrer-Policy"] =
        "strict-origin-when-cross-origin";

    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path;
        var maxAge = path.StartsWithSegments("/FileUpload", StringComparison.OrdinalIgnoreCase)
            ? TimeSpan.FromHours(1)
            : TimeSpan.FromDays(1);

        context.Context.Response.Headers.CacheControl =
            $"public,max-age={(int)maxAge.TotalSeconds},must-revalidate";
    }
});
app.UseWebOptimizer();
app.UseRouting();



// مسیرهای دیگر با احراز هویت و Permission
app.UseAuthentication();
app.UseAuthorization();
app.UsePermissionCheckMiddleware();
app.UseSessionLogMiddleware();
app.UseMiddleware<CheckFullNameMiddleware>();
app.UseEndpoints(endpoints =>
{


    endpoints.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");
});

app.Run();

void RegisterServices(IServiceCollection Services)
{
    UserDependencyContainer.RegisterServices(Services);
}


