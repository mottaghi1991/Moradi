using AutoMapper;
using Application.Legacy.Dto.ViewModel.Admin;
using Application.Legacy.Dto.ViewModel.Admin.SettingDto;
using Application.Legacy.Extensions;
using Application.Files;
using Application.Admin;
using Application.Admin;
using Application.Seo;
using Application.Legacy.Static;
using Application.MainPage;
using Application.Payment;
using Domain.Main;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using WebStore.Base;

namespace Mandella.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class SettingController : BaseController
    {
        private readonly ISiteSettingsService _siteSettings;
        private readonly IMapper _mapper;
        private readonly IOptions<Setting> _Headersetting;
        private readonly ISeoSettingService _seoSetting;
        private readonly IFileStorage _fileStorage;
        private readonly IPayment _payment;
        public SettingController(ISiteSettingsService siteSettings, IMapper mapper, IOptions<Setting> headersetting, ISeoSettingService seoSetting, IFileStorage fileStorage, IPayment payment)
        {
            _siteSettings = siteSettings;
            _mapper = mapper;
            _Headersetting = headersetting;
            _seoSetting = seoSetting;
            _fileStorage = fileStorage;
            _payment = payment;
        }
        public async Task<IActionResult> Index()
        {
            var obj = await _siteSettings.GetAsync();

            var model = _mapper.Map<SettingVm>(obj);
            model.EnabledGatewayNames = ParseEnabledGatewayNames(obj.EnabledPaymentGateways, obj.ActivePaymentGateway);
            PreparePaymentGatewayOptions();
            return View(model);



        }
        [HttpPost]
        public async Task<IActionResult> Edit(SettingVm setting)
        {
            PreparePaymentGatewayOptions();
            var supportedNames = _payment.GetSupportedGateways().Select(gateway => gateway.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            setting.EnabledGatewayNames ??= new List<string>();
            setting.EnabledGatewayNames = setting.EnabledGatewayNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (setting.EnabledGatewayNames.Count == 0)
                ModelState.AddModelError(nameof(setting.EnabledGatewayNames), "حداقل یک درگاه پرداخت باید فعال باشد.");
            else if (setting.EnabledGatewayNames.Any(name => !supportedNames.Contains(name)))
                ModelState.AddModelError(nameof(setting.EnabledGatewayNames), "یکی از درگاه‌های انتخاب‌شده معتبر نیست.");

            foreach (var (field, file) in new[]
            {
                (nameof(setting.LogoFile), setting.LogoFile),
                (nameof(setting.MainBannerFile), setting.MainBannerFile),
                (nameof(setting.IconFirstFile), setting.IconFirstFile),
                (nameof(setting.IconSecondFile), setting.IconSecondFile),
                (nameof(setting.IconThirdFile), setting.IconThirdFile)
            })
            {
                if (file != null && ImageUploadValidation.Validate(file) is string error)
                    ModelState.AddModelError(field, error);
            }
            if (!ModelState.IsValid)
            {
                PreparePaymentGatewayOptions();
                return View("Index", setting);
            }
            var old = await _siteSettings.GetAsync();
            if(setting.LogoFile!=null)
            {
                var Logoname = _fileStorage.GetFileName(setting.LogoFile);
                var path = _fileStorage.UploadFile(setting.LogoFile, Logoname, PathTools.Logo);
                if (!path.Success) { ModelState.AddModelError(nameof(setting.LogoFile), "بارگذاری تصویر با مشکل مواجه شد."); return View("Index", setting); }
                old.Logo = path.FilePath;
            }
            if (setting.MainBannerFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.MainBannerFile);
                var path = _fileStorage.UploadFile(setting.MainBannerFile, Bannername, "Banner");
                if (!path.Success) { ModelState.AddModelError(nameof(setting.MainBannerFile), "بارگذاری تصویر با مشکل مواجه شد."); return View("Index", setting); }
                old.MainBanner = path.FilePath;
            }
            if (setting.IconFirstFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconFirstFile);
                var path = _fileStorage.UploadFile(setting.IconFirstFile, Bannername, "Icon");
                if (!path.Success) { ModelState.AddModelError(nameof(setting.IconFirstFile), "بارگذاری تصویر با مشکل مواجه شد."); return View("Index", setting); }
                old.IconFirst = path.FilePath;
            }
            if (setting.IconSecondFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconSecondFile);
                var path = _fileStorage.UploadFile(setting.IconSecondFile, Bannername, "Icon");
                if (!path.Success) { ModelState.AddModelError(nameof(setting.IconSecondFile), "بارگذاری تصویر با مشکل مواجه شد."); return View("Index", setting); }
                old.IconSecond = path.FilePath;
            }
            if (setting.IconThirdFile != null)
            {
                var Bannername = _fileStorage.GetFileName(setting.IconThirdFile);
                var path = _fileStorage.UploadFile(setting.IconThirdFile, Bannername, "Icon");
                if (!path.Success) { ModelState.AddModelError(nameof(setting.IconThirdFile), "بارگذاری تصویر با مشکل مواجه شد."); return View("Index", setting); }
                old.IconThird = path.FilePath;
            }
            old.IconFirstLink = setting.IconFirstLink ?? string.Empty;
            old.IconSecondLink = setting.IconSecondLink ?? string.Empty;
            old.IconThirdLink = setting.IconThirdLink ?? string.Empty;
            old.Number1 = setting.Number1;
            old.Number2 = setting.Number2;
            old.Mobile = setting.Mobile;
            old.Email = setting.Email ?? string.Empty;
            old.MainBannerAddress = setting.MainBannerAddress;
            old.MapAddress = setting.MapAddress;
            old.SiteName = setting.SiteName;
            old.Address = setting.Address;
            old.WorkTime = setting.WorkTime;
            old.FooterDescript = setting.FooterDescript;
            old.ShowBlog = setting.ShowBlog;
            old.EnabledPaymentGateways = string.Join(',', setting.EnabledGatewayNames);
            old.ActivePaymentGateway = setting.EnabledGatewayNames[0];
           var result = await _siteSettings.UpdateAsync(old);
            if (result)
                TempData[Success] = SuccessMessage;
            else
                TempData[Error] = ErrorMessage;
            return RedirectToAction("Index");
        }

        private void PreparePaymentGatewayOptions() => ViewBag.PaymentGatewayOptions = _payment.GetSupportedGateways();

        private static List<string> ParseEnabledGatewayNames(string? configuredNames, string? legacyActiveName)
        {
            var names = (configuredNames ?? string.Empty)
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .ToList();
            if (names.Count == 0 && !string.IsNullOrWhiteSpace(legacyActiveName)) names.Add(legacyActiveName);
            return names;
        }
      
       
        //[HttpGet]
        //public async Task<IActionResult> SeoSetting()
        //{
        //    var obj = await _seoSetting.GetPublicData();
        //    return View(_mapper.Map<SeoSettingAddVm>(obj));
        //}
        //[HttpPost]
        //public async Task<IActionResult> SeoSetting(SeoSettingAddVm seoSetting)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        return View(seoSetting);
        //    }
        //    var obj = await _seoSetting.GetPublicData();

        //    if (seoSetting.OgImageFile != null)
        //    {
        //        string FIleName, FilePAth = null;
        //        FIleName = FileTools.GetFileName(seoSetting.OgImageFile);
        //        FilePAth = FileTools.UploadFile(seoSetting.OgImageFile, FIleName, "OgImage");
        //        FileTools.DeleteFile(obj.OgImage);
        //        obj.OgImage = seoSetting.CanonicalUrl + FilePAth;
        //    }
        //    obj.MetaTitle = seoSetting.MetaTitle;
        //    obj.MetaDescription = seoSetting.MetaDescription;
        //    obj.MetaKeywords = seoSetting.MetaKeywords;
        //    obj.CanonicalUrl = seoSetting.CanonicalUrl;
        //    obj.OgTitle = seoSetting.OgTitle;
        //    obj.OgDescription = seoSetting.OgDescription;
        //    var json = JsonLdBuilder.JsonLdSchemaBuilder.GenerateHomePageSchema(SiteURL, "سایت شخصی علی متقی", obj.MetaDescription);
        //    obj.JsonLdSchema = json;
        //    var result = await _seoSetting.update(obj);
        //    if (result)
        //    {
        //        TempData[Success] = SuccessMessage;
        //        return RedirectToAction("SeoSetting");
        //    }
        //    else
        //    {
        //        TempData[Error] = ErrorMessage;
        //        return View(seoSetting);
        //    }

        //}
    }
}

