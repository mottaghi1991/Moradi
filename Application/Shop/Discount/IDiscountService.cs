using Application.Legacy.Dto;
using Domain.Shop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface IDiscountService
    {
        Task<Discount> Insert(Discount discount);
        Task<ServiceResponse> update(Discount discount);
        Task<ServiceResponse> Delete(Discount discount);
        Task<Discount?> GetDiscountById(int Id);
        Task<IEnumerable<Discount>> GetDiscountsByStatus(bool? status);
        Task<Discount?> GetDiscountByCode(string code);
        Task<bool> DeactiveCode(int OrderId);

    }
}
