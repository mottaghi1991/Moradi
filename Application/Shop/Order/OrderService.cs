using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Shop;

namespace Application.Shop;

public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;
    public OrderService(IOrderRepository repository) { _repository = repository; }
    public Task<bool> CompleteCheckout(Order order, int userId, IReadOnlyCollection<int> batchIdsToDeactivate) =>
        _repository.CompleteCheckoutAsync(order, userId, batchIdsToDeactivate);
    public Task<bool> Insert(Order order) => _repository.InsertAsync(order);
    public Task<bool> Update(Order order) => _repository.UpdateAsync(order);
    public Task<Order?> GetOrderByUserId(int userId) => _repository.GetFirstByUserAsync(userId);
    public async Task<IEnumerable<Order>> GetAllOrderByUserId(int userId) => await _repository.GetByUserAsync(userId);
    public Task<bool> UpdateToFirstPay(int orderId, string Aauthority) => _repository.UpdateAuthorityAsync(orderId, Aauthority);
    public Task<bool> TrySetPendingPaymentAuthority(int orderId, int userId, string? previousAuthority, string authority) =>
        _repository.TrySetPendingAuthorityAsync(orderId, userId, previousAuthority, authority);
    public Task<Order?> GetOrderById(int orderId) => _repository.GetByIdAsync(orderId);
    public Task<Order?> GetOrderByAutority(string Autority) => _repository.GetByAuthorityAsync(Autority);
    public Task<bool> UpdateToFinaltPay(Order order) => _repository.UpdateAsync(order);
    public Task<bool> TryMarkPaid(string authority, int amount, string referenceId, DateTime paidAt) =>
        _repository.TryMarkPaidAsync(authority, amount, referenceId, paidAt);
    public async Task<IEnumerable<Order>> GetAllOrder() => await _repository.GetAllAsync();
    public async Task<Paging<Order>> GetPagedOrdersAsync(int? userId, string paymentStatus, string fullName, string mobile, int pageNumber, int pageSize)
    {
        var (items, totalCount) = await _repository.GetPageAsync(userId, paymentStatus, fullName, mobile, pageNumber, pageSize);
        return new Paging<Order> { bjects = items.ToList(), TotalCount = totalCount, pageNumber = pageNumber, pageSize = pageSize, fullName = fullName, mobile = mobile, paymentStatus = paymentStatus, userId = userId };
    }
}
