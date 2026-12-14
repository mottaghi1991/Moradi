using Application.Legacy.Dto.ViewModel.main;
using Domain.Shop;

namespace Application.Shop;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> GetAllAsync();
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPageAsync(int? userId, string paymentStatus, string fullName, string mobile, int page, int size);
    Task<IReadOnlyList<Order>> GetByUserAsync(int userId);
    Task<Order?> GetFirstByUserAsync(int userId);
    Task<Order?> GetByAuthorityAsync(string authority);
    Task<Order?> GetByIdAsync(int id);
    Task<bool> InsertAsync(Order order);
    Task<bool> CompleteCheckoutAsync(Order order, int userId, IReadOnlyCollection<int> batchIdsToDeactivate);
    Task<bool> UpdateAsync(Order order);
    Task<bool> UpdateAuthorityAsync(int id, string authority);
    Task<bool> TrySetPendingAuthorityAsync(int id, int userId, string? previousAuthority, string authority);
    Task<bool> TryMarkPaidAsync(string authority, int amount, string referenceId, DateTime paidAt);
}
