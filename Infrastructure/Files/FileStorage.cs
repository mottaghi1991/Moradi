using Application.Files;
using Application.Legacy.Dto.ViewModel.main;

namespace Infrastructure.Files;

public sealed class FileStorage : IFileStorage
{
    public string GetFileName(IUploadedFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        var shortGuid = Guid.NewGuid().ToString("N")[..8];
        var nameOnly = Path.GetFileNameWithoutExtension(file.FileName);
        if (nameOnly.Length > 8)
            nameOnly = nameOnly[..8];

        return $"{nameOnly}_{shortGuid}{extension}";
    }

    public FileUploadResult UploadFile(IUploadedFile file, string fileName, string folderName)
    {
        var result = new FileUploadResult();
        try
        {
            if (!string.Equals(folderName, "Attachment", StringComparison.OrdinalIgnoreCase))
            {
                var validationError = ImageUploadValidation.Validate(file);
                if (validationError != null)
                    return new FileUploadResult { Success = false, ErrorMessage = validationError };
            }
            var basePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "FileUpload", folderName);
            Directory.CreateDirectory(basePath);
            using var stream = new FileStream(Path.Combine(basePath, fileName), FileMode.Create);
            file.CopyTo(stream);
            result.Success = true;
            result.FilePath = $"/FileUpload/{folderName}/{fileName}";
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    public FileUploadResult DeleteFile(string path)
    {
        var result = new FileUploadResult();
        try
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", path.TrimStart('/', '\\'));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                result.Success = true;
                result.ErrorMessage = "فایل با موفقیت حذف شد";
            }
            else
            {
                result.Success = false;
                result.ErrorMessage = "فایل یافت نشد";
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    public void CheckSize(IUploadedFile file, int maxSizeMb)
    {
        if (file == null)
            throw new ArgumentNullException(nameof(file), "هیچ فایلی ارسال نشده است.");
        if (file.Length > maxSizeMb * 1024L * 1024L)
            throw new InvalidOperationException($"حجم فایل نباید بیشتر از {maxSizeMb} مگابایت باشد.");
    }
}
