using Domain.Shop;
using Application.Legacy.Dto.Shop.Address;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface IAddressService
    {
        Task<IEnumerable<ShippingAddres>> GetAddressOfUser(int UserId);
        Task<IEnumerable<ShippingAddres>> GetAloPeykAddressOfUser(int UserId);
        Task<bool> Add(ShippingAddres shippingAddres);
        Task<ShippingAddres?> GetAddresById(int addressId);
        Task<UserAddressesPageData> GetUserAddressesPageAsync(int userId);
    }
}
