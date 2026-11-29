using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Shop;

namespace Application.Shop;

public sealed class OrderService : IOrder
{
    private readonly IOrderRepository _repository;
    private readonly ICart _cart;
    private readonly IProduct _product;
    public OrderService(IOrderRepository repository, ICart cart, IProduct product) { _repository = repository; _cart = cart; _product = product; }
    public async Task<Order?> FillOrder(Cart cart, int UserId, int AddressId, int sendPrice, DeliveryMethod method)
    {
        var lines = cart.Items.Select(x => new { Item = x, Batch = x.Product.ProductBatches.FirstOrDefault(b => b.IsActive) }).ToList();
        if (lines.Any(x => x.Batch is null)) return null;
        var order = new Order { UserId = UserId, OrderDate = DateTime.UtcNow,
            Amount = lines.Sum(x => x.Batch!.Price * x.Item.Quantity), DeliveryMethod = method,
            Status = OrderStatus.Pending, ShippingAddressId = AddressId, SendPrice = sendPrice,
            TotalAmount = lines.Sum(x => x.Batch!.Price * x.Item.Quantity) + sendPrice,
            OrderItems = lines.Select(x => new OrderItem { ProductId = x.Item.ProductId, Quantity = x.Item.Quantity,
                UnitPrice = x.Item.UnitPrice, ProductBatchId = x.Item.ProductBatchId }).ToList() };
        var deactivateBatchIds = new List<int>();
        foreach (var item in order.OrderItems)
        {
            var usage = await _product.GetBatchUsageAsync(item.ProductBatchId);
            if (usage?.RemainingCount > 0) continue;
            var batch = await _product.GetProductBatchById(item.ProductBatchId);
            if (batch is not null && batch.IsActive) deactivateBatchIds.Add(batch.Id);
        }
        if (!await _repository.CompleteCheckoutAsync(order, UserId, deactivateBatchIds)) return null;
        return order;
    }
    public Task<bool> Insert(Order order) => _repository.InsertAsync(order);
    public Task<bool> Update(Order order) => _repository.UpdateAsync(order);
    public Task<Order?> GetOrderByUserId(int userId) => _repository.GetFirstByUserAsync(userId);
    public async Task<IEnumerable<Order>> GetAllOrderByUserId(int userId) => await _repository.GetByUserAsync(userId);
    public Task<bool> UpdateToFirstPay(int orderId, string Aauthority) => _repository.UpdateAuthorityAsync(orderId, Aauthority);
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
