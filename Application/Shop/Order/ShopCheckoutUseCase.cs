using Application.Legacy.Dto.Shop.Address;
using Domain;
using Domain.Shop;

namespace Application.Shop;

public interface IShopCheckoutUseCase
{
    Task<ShopOrderCreationResult> CreateOrderAsync(int userId, int addressId, int sendPrice, string? discountCode);
    Task<FinalInvoiceVM?> GetFinalInvoiceAsync(int userId, int addressId, int? deliveryPrice = null);
}

public sealed class ShopCheckoutUseCase : IShopCheckoutUseCase
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly IProductService _products;
    private readonly IAddressService _addresses;
    private readonly IDiscountService _discounts;

    public ShopCheckoutUseCase(ICartService cart, IOrderService orders, IProductService products,
        IAddressService addresses, IDiscountService discounts)
    { _cart = cart; _orders = orders; _products = products; _addresses = addresses; _discounts = discounts; }

    public async Task<FinalInvoiceVM?> GetFinalInvoiceAsync(int userId, int addressId, int? deliveryPrice = null)
    {
        var address = await _addresses.GetAddresById(addressId);
        if (address is null) return null;
        var cart = await _cart.GetCartByUserId(userId);
        if (cart is null) return null;
        var price = deliveryPrice ?? await _cart.CalculateDeliveryPriceAsync(userId, address.provinceId);
        if (price == 0) return null;
        return new FinalInvoiceVM { Address = address, Items = cart.Items, SendPrice = price };
    }

    public async Task<ShopOrderCreationResult> CreateOrderAsync(int userId, int addressId, int sendPrice, string? discountCode)
    {
        var address = await _addresses.GetAddresById(addressId);
        if (address is null) return new(null, true);
        var cart = await _cart.GetCartByUserId(userId);
        if (cart is null) return new(null, false);
        var method = sendPrice == 0 ? DeliveryMethod.Post : DeliveryMethod.AloPeyk;
        var shippingPrice = sendPrice == 0
            ? await _cart.CalculateDeliveryPriceAsync(userId, address.provinceId)
            : sendPrice * 10;
        if (shippingPrice == 0) return new(null, true);
        var order = await CreateOrderFromCartAsync(cart, userId, addressId, shippingPrice, method);
        if (order is null) return new(null, false);
        var discount = string.IsNullOrWhiteSpace(discountCode) ? null : await _discounts.GetDiscountByCode(discountCode);
        if (discount is not null)
        {
            discount.OrderId = order.Id;
            await _discounts.update(discount);
            order.TotalAmount -= order.TotalAmount * discount.Percent / 100;
            await _orders.Update(order);
        }
        return new(order, false);
    }

    private async Task<Order?> CreateOrderFromCartAsync(Cart cart, int userId, int addressId, int sendPrice, DeliveryMethod method)
    {
        var lines = cart.Items.Select(item => new { Item = item, Batch = item.Product.ProductBatches.FirstOrDefault(batch => batch.IsActive) }).ToList();
        if (lines.Any(line => line.Batch is null)) return null;
        var amount = lines.Sum(line => line.Batch!.Price * line.Item.Quantity);
        var order = new Order
        {
            UserId = userId, OrderDate = DateTime.UtcNow, Amount = amount, DeliveryMethod = method,
            Status = OrderStatus.Pending, ShippingAddressId = addressId, SendPrice = sendPrice,
            TotalAmount = amount + sendPrice,
            OrderItems = lines.Select(line => new OrderItem
            {
                ProductId = line.Item.ProductId, Quantity = line.Item.Quantity,
                UnitPrice = line.Item.UnitPrice, ProductBatchId = line.Item.ProductBatchId
            }).ToList()
        };
        var batchesToDeactivate = new List<int>();
        foreach (var item in order.OrderItems)
        {
            var usage = await _products.GetBatchUsageAsync(item.ProductBatchId);
            if (usage?.RemainingCount > 0) continue;
            var batch = await _products.GetProductBatchById(item.ProductBatchId);
            if (batch is not null && batch.IsActive) batchesToDeactivate.Add(batch.Id);
        }
        return await _orders.CompleteCheckout(order, userId, batchesToDeactivate) ? order : null;
    }
}

public sealed record ShopOrderCreationResult(Order? Order, bool InvalidAddressOrPrice);
