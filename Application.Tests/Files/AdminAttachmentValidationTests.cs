using Application.Files;
using Application.Legacy.Extensions;
using Xunit;

namespace Application.Tests.Files;

public sealed class AdminAttachmentValidationTests
{
    [Theory]
    [InlineData("audio/mpeg", new byte[] { 0x49, 0x44, 0x33, 0x04 })]
    [InlineData("audio/mp3", new byte[] { 0xFF, 0xFB, 0x90, 0x64 })]
    [InlineData("application/octet-stream", new byte[] { 0x49, 0x44, 0x33, 0x04 })]
    public void Mp3_IsAcceptedOnlyWhenExplicitlyEnabled(string contentType, byte[] data)
    {
        var file = new TestFile("voice.MP3", contentType, data);

        Assert.True(FileTools.IsValidUploadedFile(new List<IUploadedFile> { file }, allowMp3: true));
        Assert.False(FileTools.IsValidUploadedFile(new List<IUploadedFile> { file }));
    }

    [Theory]
    [InlineData("audio/mpeg", new byte[] { 0x25, 0x50, 0x44, 0x46 })]
    [InlineData("image/png", new byte[] { 0x49, 0x44, 0x33, 0x04 })]
    public void Mp3_WithInvalidContentOrMime_IsRejected(string contentType, byte[] data)
    {
        Assert.False(FileTools.IsValidUploadedFile(new List<IUploadedFile> { new TestFile("voice.mp3", contentType, data) }, allowMp3: true));
    }

    private sealed class TestFile(string fileName, string contentType, byte[] data) : IUploadedFile
    {
        public string FileName => fileName;
        public string ContentType => contentType;
        public long Length => data.Length;
        public Stream OpenReadStream() => new MemoryStream(data);
        public void CopyTo(Stream target) => target.Write(data);
    }
}
