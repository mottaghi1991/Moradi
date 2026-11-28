using Domain.Shop;

namespace Application.Shop;

public interface IAddressRepository
{
    Task<IReadOnlyList<ShippingAddres>> GetForUserAsync(int userId, bool deliveryAddress);
    Task<ShippingAddres?> GetByIdAsync(int id);
    Task<bool> InsertAsync(ShippingAddres address);
}
