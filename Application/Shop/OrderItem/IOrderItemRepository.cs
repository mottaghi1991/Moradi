using Domain.Shop;

namespace Application.Shop;

public interface IOrderItemRepository
{
    Task<int> GetCommittedQuantityByBatchAsync(int batchId);
    Task<IReadOnlyList<OrderItem>> GetByBatchAsync(int batchId);
    Task<IReadOnlyList<OrderItem>> GetCommittedByBatchAsync(int batchId);
}
