using Application.Files;

namespace DrMoradi.Files;

public sealed class UploadedFileAdapter(IFormFile file) : IUploadedFile
{
    public string FileName => file.FileName;
    public string ContentType => file.ContentType;
    public long Length => file.Length;
    public Stream OpenReadStream() => file.OpenReadStream();
    public void CopyTo(Stream target) => file.CopyTo(target);
}
