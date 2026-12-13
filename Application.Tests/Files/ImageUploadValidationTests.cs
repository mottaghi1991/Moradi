using Application.Files;
using Xunit;

namespace Application.Tests.Files;

public sealed class ImageUploadValidationTests
{
    [Fact]
    public void Validate_ValidPngAtSizeLimit_AcceptsFile()
    {
        var file = new TestFile("image.png", 1024 * 1024, new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a });
        Assert.Null(ImageUploadValidation.Validate(file));
    }

    [Fact]
    public void Validate_OverSizeLimit_RejectsFile()
    {
        var file = new TestFile("image.png", 1024 * 1024 + 1, new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a });
        Assert.NotNull(ImageUploadValidation.Validate(file));
    }

    [Theory]
    [InlineData("image.png")]
    [InlineData("image.exe")]
    public void Validate_InvalidContentOrExtension_RejectsFile(string name)
    {
        var file = new TestFile(name, 12, new byte[] { 0xff, 0xd8, 0xff });
        Assert.NotNull(ImageUploadValidation.Validate(file));
    }

    private sealed class TestFile(string name, long length, byte[] data) : IUploadedFile
    {
        public string FileName => name;
        public string ContentType => "image/png";
        public long Length => length;
        public Stream OpenReadStream() => new MemoryStream(data);
        public void CopyTo(Stream target) => target.Write(data);
    }
}
