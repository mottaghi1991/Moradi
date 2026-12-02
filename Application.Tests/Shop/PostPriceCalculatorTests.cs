using Application.Shop;
using Domain.Shop;
using Xunit;

namespace Application.Tests.Shop;

public sealed class PostPriceCalculatorTests
{
    private readonly PostPriceCalculator _calculator = new();

    [Fact]
    public void Calculate_WhenPriceListIsEmpty_ReturnsZero()
    {
        var result = _calculator.Calculate(1, []);

        Assert.Equal(0, result);
    }

    [Fact]
    public void Calculate_WhenWeightIsBelowFirstPrice_ReturnsFirstPrice()
    {
        var prices = Prices((1, 100), (2, 180));

        var result = _calculator.Calculate(0.5m, prices);

        Assert.Equal(100, result);
    }

    [Fact]
    public void Calculate_WhenWeightExactlyMatchesPrice_ReturnsMatchingPrice()
    {
        var prices = Prices((1, 100), (2, 180));

        var result = _calculator.Calculate(2, prices);

        Assert.Equal(180, result);
    }

    [Fact]
    public void Calculate_WhenWeightIsBetweenPrices_ReturnsNextPrice()
    {
        var prices = Prices((1, 100), (2, 180), (3, 250));

        var result = _calculator.Calculate(1.5m, prices);

        Assert.Equal(180, result);
    }

    [Fact]
    public void Calculate_WhenPricesAreUnordered_UsesWeightOrder()
    {
        var prices = Prices((3, 250), (1, 100), (2, 180));

        var result = _calculator.Calculate(1.5m, prices);

        Assert.Equal(180, result);
    }

    private static PostPrice[] Prices(params (int Weight, int Price)[] entries) =>
        entries.Select(entry => new PostPrice
        {
            Weight = entry.Weight,
            Price = entry.Price
        }).ToArray();
}
