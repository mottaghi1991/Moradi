using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ProvinceServiceTests
{
    [Fact]
    public async Task CalculateShippingPriceAsync_UsesActivePricesForRequestedProvince()
    {
        var prices = new List<PostPrice> { new() { Weight = 1, Price = 100 } };
        var repository = new Mock<IProvinceRepository>();
        var calculator = new Mock<IPostPriceCalculator>();
        repository.Setup(x => x.GetActivePricesByProvinceAsync(3)).ReturnsAsync(prices);
        calculator.Setup(x => x.Calculate(2.5m, prices)).Returns(350);
        var service = new ProvinceService(repository.Object, calculator.Object);

        var result = await service.CalculateShippingPriceAsync(3, 2.5m);

        Assert.Equal(350, result);
        repository.Verify(x => x.GetActivePricesByProvinceAsync(3), Times.Once);
        calculator.Verify(x => x.Calculate(2.5m, prices), Times.Once);
    }
}
