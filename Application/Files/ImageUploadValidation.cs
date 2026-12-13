namespace Application.Files;

public static class ImageUploadValidation
{
    public static string? Validate(IUploadedFile file)
    {
        if (file.Length <= 0)
            return "فایل تصویر خالی است.";
        if (file.Length > 1024L * 1024)
            return "حجم تصویر نمی‌تواند بیشتر از ۱ مگابایت باشد.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        using var stream = file.OpenReadStream();
        var header = new byte[12];
        var count = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        var valid = extension switch
        {
            ".jpg" or ".jpeg" => count >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            ".png" => count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            ".webp" => count >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
        return valid ? null : "فرمت تصویر مجاز نیست؛ فقط JPG، PNG و WebP پذیرفته می‌شود.";
    }
}
