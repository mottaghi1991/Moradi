using Domain.Shop;

namespace Application.Shop;

public sealed class ProvinceService : IProvince
{
    private readonly IProvinceRepository _repository;

    public ProvinceService(IProvinceRepository repository) => _repository = repository;

    public Task<IEnumerable<Province>> GetAll() => AsEnumerable(_repository.GetAllAsync());
    public Task<IEnumerable<City>> GetAllCityByProId(int ProId) => AsEnumerable(_repository.GetCitiesAsync(ProId));
    public Task<IEnumerable<PostPrice>> GetAllPrice() => AsEnumerable(_repository.GetPricesAsync());
    public Task<IEnumerable<PostPrice>> GetAllPriceByProvicedid(int provicedid) => AsEnumerable(_repository.GetPricesAsync(provicedid));
    public Task<PostPrice?> GetPriceById(int postpriceId) => _repository.GetPriceByIdAsync(postpriceId);
    public Task<bool> InsertPrice(PostPrice postPrice) => _repository.InsertPriceAsync(postPrice);
    public Task<bool> UpdatePrice(PostPrice postPrice) => _repository.UpdatePriceAsync(postPrice);
    public Task<bool> DeletePrice(PostPrice postPrice) => _repository.DeletePriceAsync(postPrice);

    public async Task<int> PriceValue(int provinceId, decimal weight)
    {
        var prices = (await _repository.GetActivePricesByProvinceAsync(provinceId)).OrderBy(x => x.Weight).ToList();
        if (prices.Count == 0) return 0;
        if (weight <= prices[0].Weight) return prices[0].Price;

        var matchingPrice = prices.FirstOrDefault(x => x.Weight == weight);
        if (matchingPrice is not null) return matchingPrice.Price;

        for (var i = 0; i < prices.Count - 1; i++)
            if (weight > prices[i].Weight && weight <= prices[i + 1].Weight)
                return prices[i + 1].Price;

        var last = prices[^1];
        var total = 0;
        while (weight > 0)
        {
            total += last.Price;
            weight -= last.Weight;
        }
        return total;
    }

    private static async Task<IEnumerable<T>> AsEnumerable<T>(Task<IReadOnlyList<T>> task) => await task;
}
