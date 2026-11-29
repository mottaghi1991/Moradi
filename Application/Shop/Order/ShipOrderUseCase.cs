using Application.Sms;
using Domain;
using Domain.Shop;

namespace Application.Shop;

public sealed class ShipOrderUseCase : IShipOrderUseCase
{
    private readonly IOrder _orders;
    private readonly ISms _sms;

    public ShipOrderUseCase(IOrder orders, ISms sms)
    {
        _orders = orders;
        _sms = sms;
    }

    public async Task<ShipOrderResult> Execute(int orderId, DateTime sendDate, string postIdentity)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order == null)
            return new(ShipOrderOutcome.NotFound);

        order.SendDate = sendDate;
        order.PostIdentity = postIdentity;
        order.Status = OrderStatus.Shipped;
        if (!await _orders.Update(order))
            return new(ShipOrderOutcome.SaveFailed);

        if (order.User != null)
            await _sms.ProductSend(order.User.UserName, 1466234, ".");

        return new(ShipOrderOutcome.Updated, order);
    }

    public async Task<ShipOrderResult> MarkDelivered(int orderId)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order == null)
            return new(ShipOrderOutcome.NotFound);
        if (order.Status != OrderStatus.Shipped)
            return new(ShipOrderOutcome.InvalidStatus, order);

        order.Status = OrderStatus.Delivered;
        return await _orders.Update(order)
            ? new(ShipOrderOutcome.Updated, order)
            : new(ShipOrderOutcome.SaveFailed, order);
    }
}
