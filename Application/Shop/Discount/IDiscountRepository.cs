using Domain.Shop;

namespace Application.Shop;

public interface IDiscountRepository
{
    Task<Discount?> GetByIdAsync(int id);
    Task<Discount?> GetAvailableByCodeAsync(string code);
    Task<IReadOnlyList<Discount>> GetByStatusAsync(bool? status);
    Task<Discount?> GetByOrderIdAsync(int orderId);
    Task<Discount> InsertAsync(Discount discount);
    Task<Discount?> UpdateAsync(Discount discount);
}
