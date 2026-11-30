using Domain.Shop;

namespace Application.Shop;

public sealed class OrderItemService : IOrderItemService
{
    private readonly IOrderItemRepository _repository;
    public OrderItemService(IOrderItemRepository repository) => _repository = repository;
    public Task<int> GetSumOrderItembyBatchId(int BatchId) => _repository.GetCommittedQuantityByBatchAsync(BatchId);
    public async Task<IEnumerable<OrderItem>> GetAllByBatchId(int BatchId) => await _repository.GetByBatchAsync(BatchId);
    public async Task<IEnumerable<OrderItem>> GetAllPaidItemByBatchId(int BatchId) => await _repository.GetCommittedByBatchAsync(BatchId);
}
