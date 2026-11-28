using Domain.Shop;

namespace Application.Shop;

public sealed class AddressService : IAddress
{
    private readonly IAddressRepository _repository;
    public AddressService(IAddressRepository repository) => _repository = repository;
    public async Task<IEnumerable<ShippingAddres>> GetAddressOfUser(int UserId) => await _repository.GetForUserAsync(UserId, false);
    public async Task<IEnumerable<ShippingAddres>> GetAloPeykAddressOfUser(int UserId) => await _repository.GetForUserAsync(UserId, true);
    public Task<bool> Add(ShippingAddres shippingAddres) => _repository.InsertAsync(shippingAddres);
    public Task<ShippingAddres?> GetAddresById(int addressId) => _repository.GetByIdAsync(addressId);
}
