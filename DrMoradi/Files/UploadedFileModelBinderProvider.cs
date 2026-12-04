using Application.Files;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace DrMoradi.Files;

public sealed class UploadedFileModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = context.Metadata.ModelType;
        if (type != typeof(IUploadedFile) && type != typeof(List<IUploadedFile>))
            return null;

        var nativeType = type == typeof(IUploadedFile) ? typeof(IFormFile) : typeof(List<IFormFile>);
        return new UploadedFileModelBinder(
            context.MetadataProvider.GetMetadataForType(nativeType),
            new FormFileModelBinder(context.Services.GetRequiredService<ILoggerFactory>()));
    }

    private sealed class UploadedFileModelBinder(ModelMetadata nativeMetadata, IModelBinder nativeBinder) : IModelBinder
    {
        public async Task BindModelAsync(ModelBindingContext context)
        {
            var originalMetadata = context.ModelMetadata;
            try
            {
                context.ModelMetadata = nativeMetadata;
                await nativeBinder.BindModelAsync(context);
                if (context.Result.Model is IFormFile file)
                    context.Result = ModelBindingResult.Success(new UploadedFileAdapter(file));
                else if (context.Result.Model is IEnumerable<IFormFile> files)
                    context.Result = ModelBindingResult.Success(files.Select(file => (IUploadedFile)new UploadedFileAdapter(file)).ToList());
            }
            finally
            {
                context.ModelMetadata = originalMetadata;
            }
        }
    }
}
