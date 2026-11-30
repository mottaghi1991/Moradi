using Application.Delivery;
using Application.Sms;
using Domain;
using Domain.Shop;

namespace Application.Shop;

public interface IOrderFulfillmentUseCase
{
    Task<ShipOrderResult> ShipAsync(int orderId, DateTime sendDate, string postIdentity);
    Task<ShipOrderResult> MarkDeliveredAsync(int orderId);
    Task<bool?> CreateAloPeykOrderAsync(int orderId);
}

public sealed class OrderFulfillmentUseCase : IOrderFulfillmentUseCase
{
    private readonly IOrderService _orders;
    private readonly ISms _sms;
    private readonly IDelivery _delivery;
    public OrderFulfillmentUseCase(IOrderService orders, ISms sms, IDelivery delivery)
    { _orders = orders; _sms = sms; _delivery = delivery; }

    public async Task<ShipOrderResult> ShipAsync(int orderId, DateTime sendDate, string postIdentity)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order is null) return new(ShipOrderOutcome.NotFound);
        order.SendDate = sendDate;
        order.PostIdentity = postIdentity;
        order.Status = OrderStatus.Shipped;
        if (!await _orders.Update(order)) return new(ShipOrderOutcome.SaveFailed);
        if (order.User is not null) await _sms.ProductSend(order.User.UserName, 1466234, ".");
        return new(ShipOrderOutcome.Updated, order);
    }

    public async Task<ShipOrderResult> MarkDeliveredAsync(int orderId)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order is null) return new(ShipOrderOutcome.NotFound);
        if (order.Status != OrderStatus.Shipped) return new(ShipOrderOutcome.InvalidStatus, order);
        order.Status = OrderStatus.Delivered;
        return await _orders.Update(order)
            ? new(ShipOrderOutcome.Updated, order)
            : new(ShipOrderOutcome.SaveFailed, order);
    }

    public async Task<bool?> CreateAloPeykOrderAsync(int orderId)
    {
        var order = await _orders.GetOrderById(orderId);
        return order is null ? null : await _delivery.CreateAloPeykOrderAsync(order, order.ShippingAddress, order.User);
    }
}

public enum ShipOrderOutcome { Updated, NotFound, InvalidStatus, SaveFailed }
public sealed record ShipOrderResult(ShipOrderOutcome Outcome, Order? Order = null);
