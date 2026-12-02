using Application.Delivery;
using Application.Shop;
using Application.Sms;
using Domain;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class OrderFulfillmentUseCaseTests
{
    [Fact]
    public async Task ShipAsync_WhenOrderIsMissing_ReturnsNotFound()
    {
        var (useCase, orders, sms, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(5)).ReturnsAsync((Order?)null);

        var result = await useCase.ShipAsync(5, DateTime.UtcNow, "POST-1");

        Assert.Equal(ShipOrderOutcome.NotFound, result.Outcome);
        sms.Verify(x => x.ProductSend(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ShipAsync_WhenSaveSucceeds_UpdatesShippingDetailsAndNotifiesUser()
    {
        var order = new Order { Id = 5, User = new Domain.User.MyUser { UserName = "09123456789" } };
        var (useCase, orders, sms, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(5)).ReturnsAsync(order);
        orders.Setup(x => x.Update(order)).ReturnsAsync(true);
        var date = new DateTime(2026, 5, 2);

        var result = await useCase.ShipAsync(5, date, "POST-1");

        Assert.Equal(ShipOrderOutcome.Updated, result.Outcome);
        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(date, order.SendDate);
        Assert.Equal("POST-1", order.PostIdentity);
        sms.Verify(x => x.ProductSend("09123456789", 1466234, "."), Times.Once);
    }

    [Fact]
    public async Task MarkDeliveredAsync_WhenOrderIsNotShipped_ReturnsInvalidStatusWithoutSaving()
    {
        var order = new Order { Id = 5, Status = OrderStatus.Pending };
        var (useCase, orders, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(5)).ReturnsAsync(order);

        var result = await useCase.MarkDeliveredAsync(5);

        Assert.Equal(ShipOrderOutcome.InvalidStatus, result.Outcome);
        orders.Verify(x => x.Update(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task MarkDeliveredAsync_WhenOrderIsShipped_MarksItDelivered()
    {
        var order = new Order { Id = 5, Status = OrderStatus.Shipped };
        var (useCase, orders, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(5)).ReturnsAsync(order);
        orders.Setup(x => x.Update(order)).ReturnsAsync(true);

        var result = await useCase.MarkDeliveredAsync(5);

        Assert.Equal(ShipOrderOutcome.Updated, result.Outcome);
        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public async Task CreateAloPeykOrderAsync_WhenOrderIsMissing_ReturnsNull()
    {
        var (useCase, orders, _, delivery) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(5)).ReturnsAsync((Order?)null);

        var result = await useCase.CreateAloPeykOrderAsync(5);

        Assert.Null(result);
        delivery.Verify(x => x.CreateAloPeykOrderAsync(It.IsAny<Order>(), It.IsAny<ShippingAddres>(), It.IsAny<Domain.User.MyUser>()), Times.Never);
    }

    private static (OrderFulfillmentUseCase UseCase, Mock<IOrderService> Orders, Mock<ISms> Sms, Mock<IDelivery> Delivery)
        CreateUseCase()
    {
        var orders = new Mock<IOrderService>();
        var sms = new Mock<ISms>();
        var delivery = new Mock<IDelivery>();
        return (new OrderFulfillmentUseCase(orders.Object, sms.Object, delivery.Object), orders, sms, delivery);
    }
}
