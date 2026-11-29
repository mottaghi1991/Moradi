using Application.Legacy.Dto.Shop.Address;
using Domain.Shop;

namespace Application.Shop;

public interface IGetUserAddressesPageQuery
{
    Task<UserAddressesPageData> ExecuteAsync(int userId);
}

public sealed record UserAddressesPageData(IEnumerable<Province> Provinces, GetAddressOfUserVM Addresses);
