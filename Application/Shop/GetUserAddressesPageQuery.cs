using Application.Legacy.Dto.Shop.Address;

namespace Application.Shop;

public sealed class GetUserAddressesPageQuery : IGetUserAddressesPageQuery
{
    private readonly IProvince _provinces;
    private readonly IAddress _addresses;

    public GetUserAddressesPageQuery(IProvince provinces, IAddress addresses)
    {
        _provinces = provinces;
        _addresses = addresses;
    }

    public async Task<UserAddressesPageData> ExecuteAsync(int userId) => new(
        await _provinces.GetAll(),
        new GetAddressOfUserVM
        {
            OldAddress = await _addresses.GetAddressOfUser(userId),
            NewAddress = null
        });
}
