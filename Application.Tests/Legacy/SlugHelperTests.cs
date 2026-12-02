using Application.Legacy.Extensions;
using Xunit;

namespace Application.Tests.Legacy;

public sealed class SlugHelperTests
{
    [Theory]
    [InlineData("  Hello, World!  ", "hello-world")]
    [InlineData("سلام دنیا", "سلام-دنیا")]
    [InlineData("one---two", "one---two")]
    public void GenerateSlug_NormalizesText(string input, string expected)
    {
        var result = SlugHelper.GenerateSlug(input);

        Assert.Equal(expected, result);
    }
}
