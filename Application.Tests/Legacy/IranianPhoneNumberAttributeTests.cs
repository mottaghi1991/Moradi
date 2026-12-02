using Application.Legacy.Attributes;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace Application.Tests.Legacy;

public sealed class IranianPhoneNumberAttributeTests
{
    private readonly IranianPhoneNumberAttribute _attribute = new();
    private readonly ValidationContext _context = new(new object());

    [Theory]
    [InlineData("09123456789")]
    [InlineData("09901234567")]
    public void GetValidationResult_WhenNumberHasElevenDigitsAndStartsWith09_ReturnsSuccess(string phone)
    {
        var result = _attribute.GetValidationResult(phone, _context);

        Assert.Equal(ValidationResult.Success, result);
    }

    [Theory]
    [InlineData("9123456789")]
    [InlineData("08123456789")]
    [InlineData("0912345678")]
    [InlineData("091234567890")]
    public void GetValidationResult_WhenNumberHasInvalidFormat_ReturnsError(string phone)
    {
        var result = _attribute.GetValidationResult(phone, _context);

        Assert.NotNull(result);
        Assert.NotEqual(ValidationResult.Success, result);
    }
}
