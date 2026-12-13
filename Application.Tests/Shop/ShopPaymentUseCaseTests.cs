using Application.Legacy.Enums;
using Application.Payment;
using Application.Shop;
using Application.Sms;
using Application.Users;
using Domain;
using Domain.Payment;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ShopPaymentUseCaseTests
{
    [Fact]
    public async Task StartAsync_WhenOrderIsMissing_ReturnsNullWithoutRequestingPayment()
    {
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync((Order?)null);

        var result = await useCase.StartAsync(9, "09123456789", "/shop");

        Assert.Null(result);
        payment.Verify(x => x.FirstRequestPayment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StoreType>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task StartAsync_WhenOrderExists_RequestsPaymentForOrderAmount()
    {
        var order = new Order { Id = 9, TotalAmount = 1250 };
        var response = new PaymentFirstResponse();
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync(order);
        payment.Setup(x => x.FirstRequestPayment(9, 1250, It.IsAny<string>(), It.IsAny<string>(), string.Empty,
            "09123456789", StoreType.Shop, false, "/shop")).ReturnsAsync(response);

        var result = await useCase.StartAsync(9, "09123456789", "/shop");

        Assert.Same(response, result);
        payment.Verify(x => x.FirstRequestPayment(9, 1250, It.IsAny<string>(), It.IsAny<string>(), string.Empty,
            "09123456789", StoreType.Shop, false, "/shop"), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_WhenVerificationFails_DoesNotRunFulfillment()
    {
        var order = new Order { Id = 9, TotalAmount = 100, OrderItems = new List<OrderItem>() };
        var (useCase, orders, payment, products, discounts, sms) = CreateUseCase();
        orders.Setup(x => x.GetOrderByAutority("AUTH")).ReturnsAsync(order);
        payment.Setup(x => x.VerifyPayment("AUTH", 100, StoreType.Shop, false, It.IsAny<Func<Task>>()))
            .ReturnsAsync(new PaymentFinalResponse { Error = new PaymentFinalResponse.Errors { code = 1 } });

        var result = await useCase.CompleteAsync("AUTH");

        Assert.False(result.PaymentSucceeded);
        Assert.False(result.FulfillmentClaimed);
        products.Verify(x => x.DeactivateBatchAsync(It.IsAny<int>()), Times.Never);
        discounts.Verify(x => x.DeactiveCode(It.IsAny<int>()), Times.Never);
        sms.Verify(x => x.AdminAlarmProduct(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CompleteAsync_WhenPaymentWasClaimed_DeactivatesFirstBatchAndDiscount()
    {
        var user = new Domain.User.MyUser { UserName = "09123456789", FullName = "Test User" };
        var order = new Order
        {
            Id = 9,
            UserId = 4,
            TotalAmount = 100,
            DeliveryMethod = DeliveryMethod.Post,
            OrderItems = new List<OrderItem> { new() { ProductBatchId = 12 }, new() { ProductBatchId = 13 } }
        };
        var (useCase, orders, payment, products, discounts, users, _) = CreateUseCaseWithUsers();
        orders.Setup(x => x.GetOrderByAutority("AUTH")).ReturnsAsync(order);
        var verified = false;
        payment.Setup(x => x.VerifyPayment("AUTH", 100, StoreType.Shop, false, It.IsAny<Func<Task>>()))
            .Returns(async (string authority, int amount, StoreType type, bool sandbox, Func<Task> applyDatabaseEffects) =>
            {
                if (verified)
                    return new PaymentFinalResponse { data = new() { code = 101, ref_id = "REF-1" } };

                await applyDatabaseEffects();
                verified = true;
                return new PaymentFinalResponse { FulfillmentClaimed = true, data = new() { code = 100, ref_id = "REF-1" } };
            });
        users.Setup(x => x.GetUserByUserId(4)).ReturnsAsync(user);

        var result = await useCase.CompleteAsync("AUTH");
        var repeatedResult = await useCase.CompleteAsync("AUTH");

        Assert.True(result.PaymentSucceeded);
        Assert.True(result.FulfillmentClaimed);
        Assert.True(repeatedResult.PaymentSucceeded);
        Assert.False(repeatedResult.FulfillmentClaimed);
        products.Verify(x => x.DeactivateBatchAsync(12), Times.Once);
        products.Verify(x => x.DeactivateBatchAsync(13), Times.Never);
        discounts.Verify(x => x.DeactiveCode(9), Times.Once);
    }

    private static (ShopPaymentUseCase UseCase, Mock<IOrderService> Orders, Mock<IPayment> Payment,
        Mock<IProductService> Products, Mock<IDiscountService> Discounts, Mock<ISms> Sms) CreateUseCase()
    {
        var orders = new Mock<IOrderService>();
        var payment = new Mock<IPayment>();
        var products = new Mock<IProductService>();
        var discounts = new Mock<IDiscountService>();
        var users = new Mock<IUserService>();
        var sms = new Mock<ISms>();
        return (new ShopPaymentUseCase(orders.Object, payment.Object, products.Object, discounts.Object, users.Object, sms.Object),
            orders, payment, products, discounts, sms);
    }

    private static (ShopPaymentUseCase UseCase, Mock<IOrderService> Orders, Mock<IPayment> Payment,
        Mock<IProductService> Products, Mock<IDiscountService> Discounts, Mock<IUserService> Users, Mock<ISms> Sms)
        CreateUseCaseWithUsers()
    {
        var orders = new Mock<IOrderService>();
        var payment = new Mock<IPayment>();
        var products = new Mock<IProductService>();
        var discounts = new Mock<IDiscountService>();
        var users = new Mock<IUserService>();
        var sms = new Mock<ISms>();
        return (new ShopPaymentUseCase(orders.Object, payment.Object, products.Object, discounts.Object, users.Object, sms.Object),
            orders, payment, products, discounts, users, sms);
    }
}
