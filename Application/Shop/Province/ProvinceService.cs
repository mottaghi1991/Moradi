using Domain.Shop;

namespace Application.Shop;

public sealed class ProvinceService : IProvinceService
{
    private readonly IProvinceRepository _repository;
    private readonly IPostPriceCalculator _priceCalculator;

    public ProvinceService(IProvinceRepository repository, IPostPriceCalculator priceCalculator)
    {
        _repository = repository;
        _priceCalculator = priceCalculator;
    }

    public Task<IEnumerable<Province>> GetAll() => AsEnumerable(_repository.GetAllAsync());
    public Task<IEnumerable<City>> GetAllCityByProId(int ProId) => AsEnumerable(_repository.GetCitiesAsync(ProId));
    public Task<IEnumerable<PostPrice>> GetAllPrice() => AsEnumerable(_repository.GetPricesAsync());
    public Task<IEnumerable<PostPrice>> GetAllPriceByProvicedid(int provicedid) => AsEnumerable(_repository.GetPricesAsync(provicedid));
    public Task<PostPrice?> GetPriceById(int postpriceId) => _repository.GetPriceByIdAsync(postpriceId);
    public Task<bool> InsertPrice(PostPrice postPrice) => _repository.InsertPriceAsync(postPrice);
    public Task<bool> UpdatePrice(PostPrice postPrice) => _repository.UpdatePriceAsync(postPrice);
    public Task<bool> DeletePrice(PostPrice postPrice) => _repository.DeletePriceAsync(postPrice);

    public async Task<int> CalculateShippingPriceAsync(int provinceId, decimal weight) =>
        _priceCalculator.Calculate(weight,
            await _repository.GetActivePricesByProvinceAsync(provinceId));

    private static async Task<IEnumerable<T>> AsEnumerable<T>(Task<IReadOnlyList<T>> task) => await task;
}
