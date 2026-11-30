using Domain.Shop;

namespace Application.Shop;

public interface IPostPriceCalculator
{
    int Calculate(decimal weight, IEnumerable<PostPrice> prices);
}

public sealed class PostPriceCalculator : IPostPriceCalculator
{
    public int Calculate(decimal weight, IEnumerable<PostPrice> provincePrices)
    {
        var prices = provincePrices.OrderBy(price => price.Weight).ToList();
        if (prices.Count == 0) return 0;
        if (weight <= prices[0].Weight) return prices[0].Price;

        var exactPrice = prices.FirstOrDefault(price => price.Weight == weight);
        if (exactPrice is not null) return exactPrice.Price;

        for (var index = 0; index < prices.Count - 1; index++)
            if (weight > prices[index].Weight && weight <= prices[index + 1].Weight)
                return prices[index + 1].Price;

        var last = prices[^1];
        var total = 0;
        while (weight > 0)
        {
            total += last.Price;
            weight -= last.Weight;
        }
        return total;
    }
}
