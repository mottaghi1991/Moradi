using Application.Delivery;

namespace Application.Shop;

public sealed class CreateAloPeykOrderUseCase : ICreateAloPeykOrderUseCase
{
    private readonly IOrder _orders;
    private readonly IDelivery _delivery;

    public CreateAloPeykOrderUseCase(IOrder orders, IDelivery delivery)
    {
        _orders = orders;
        _delivery = delivery;
    }

    public async Task<bool?> Execute(int orderId)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order == null)
            return null;

        return await _delivery.CreateAloPeykOrderAsync(order, order.ShippingAddress, order.User);
    }
}
