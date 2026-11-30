using Domain.Shop;
using Application.Legacy.Dto.Shop.Address;

namespace Application.Shop;

public sealed class AddressService : IAddressService
{
    private readonly IAddressRepository _repository;
    private readonly IProvinceService _provinces;
    public AddressService(IAddressRepository repository, IProvinceService provinces)
    {
        _repository = repository;
        _provinces = provinces;
    }
    public async Task<IEnumerable<ShippingAddres>> GetAddressOfUser(int UserId) => await _repository.GetForUserAsync(UserId, false);
    public async Task<IEnumerable<ShippingAddres>> GetAloPeykAddressOfUser(int UserId) => await _repository.GetForUserAsync(UserId, true);
    public Task<bool> Add(ShippingAddres shippingAddres) => _repository.InsertAsync(shippingAddres);
    public Task<ShippingAddres?> GetAddresById(int addressId) => _repository.GetByIdAsync(addressId);
    public async Task<UserAddressesPageData> GetUserAddressesPageAsync(int userId) => new(
        await _provinces.GetAll(),
        new GetAddressOfUserVM { OldAddress = await GetAddressOfUser(userId), NewAddress = null });
}

public sealed record UserAddressesPageData(IEnumerable<Province> Provinces, GetAddressOfUserVM Addresses);
