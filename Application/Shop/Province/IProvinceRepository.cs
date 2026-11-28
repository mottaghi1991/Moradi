using Domain.Shop;

namespace Application.Shop;

public interface IProvinceRepository
{
    Task<IReadOnlyList<Province>> GetAllAsync();
    Task<IReadOnlyList<City>> GetCitiesAsync(int provinceId);
    Task<IReadOnlyList<PostPrice>> GetPricesAsync(int? provinceId = null);
    Task<PostPrice?> GetPriceByIdAsync(int id);
    Task<bool> InsertPriceAsync(PostPrice price);
    Task<bool> UpdatePriceAsync(PostPrice price);
    Task<bool> DeletePriceAsync(PostPrice price);
    Task<IReadOnlyList<PostPrice>> GetActivePricesByProvinceAsync(int provinceId);
}
