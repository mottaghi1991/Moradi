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

        var result = await useCase.StartAsync(9, 4, "09123456789", "/shop");

        Assert.Null(result);
        payment.Verify(x => x.FirstRequestPayment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StoreType>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task StartAsync_WhenOrderExists_RequestsPaymentForOrderAmount()
    {
        var order = new Order { Id = 9, UserId = 4, Status = OrderStatus.Pending, TotalAmount = 1250 };
        var response = new PaymentFirstResponse();
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync(order);
        payment.Setup(x => x.FirstRequestPayment(9, 1250, It.IsAny<string>(), It.IsAny<string>(), string.Empty,
            "09123456789", StoreType.Shop, false, "/shop")).ReturnsAsync(response);

        var result = await useCase.StartAsync(9, 4, "09123456789", "/shop");

        Assert.Same(response, result);
        payment.Verify(x => x.FirstRequestPayment(9, 1250, It.IsAny<string>(), It.IsAny<string>(), string.Empty,
            "09123456789", StoreType.Shop, false, "/shop"), Times.Once);
    }

    [Theory]
    [InlineData(5, OrderStatus.Pending, null)]
    [InlineData(4, OrderStatus.Paid, null)]
    public async Task StartAsync_WhenOrderCannotBePaid_DoesNotRequestGateway(int ownerId, OrderStatus status, string? authority)
    {
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync(new Order
        {
            Id = 9, UserId = ownerId, Status = status, PaymentAuthority = authority!
        });

        var result = await useCase.StartAsync(9, 4, "09123456789", "/shop");

        Assert.Null(result);
        payment.Verify(x => x.FirstRequestPayment(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StoreType>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task StartAsync_WhenPreviousAttemptExists_ReplacesItsAuthority()
    {
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync(new Order
        {
            Id = 9, UserId = 4, Status = OrderStatus.Pending, TotalAmount = 100, PaymentAuthority = "OLD"
        });
        payment.Setup(x => x.FirstRequestPayment(9, 100, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), StoreType.Shop, false, It.IsAny<string>()))
            .ReturnsAsync(new PaymentFirstResponse { data = new() { authority = "NEW" } });
        orders.Setup(x => x.TrySetPendingPaymentAuthority(9, 4, "OLD", "NEW")).ReturnsAsync(true);

        var result = await useCase.StartAsync(9, 4, "09123456789", "/shop");

        Assert.Equal("NEW", result?.data?.authority);
        orders.Verify(x => x.TrySetPendingPaymentAuthority(9, 4, "OLD", "NEW"), Times.Once);
    }

    [Fact]
    public async Task StartAsync_WhenAnotherRequestClaimedOrder_ReturnsError()
    {
        var (useCase, orders, payment, _, _, _) = CreateUseCase();
        orders.Setup(x => x.GetOrderById(9)).ReturnsAsync(new Order { Id = 9, UserId = 4, Status = OrderStatus.Pending, TotalAmount = 100 });
        payment.Setup(x => x.FirstRequestPayment(9, 100, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), StoreType.Shop, false, It.IsAny<string>()))
            .ReturnsAsync(new PaymentFirstResponse { data = new() { authority = "AUTH" } });
        orders.Setup(x => x.TrySetPendingPaymentAuthority(9, 4, null, "AUTH")).ReturnsAsync(false);

        var result = await useCase.StartAsync(9, 4, "09123456789", "/shop");

        Assert.NotNull(result?.Error);
        Assert.Null(result.data);
    }

    [Fact]
    public async Task CompleteAsync_WhenVerificationFails_DoesNotRunFulfillment()
    {
        var order = new Order { Id = 9, TotalAmount = 100, OrderItems = new List<OrderItem>() };
        var (useCase, orders, payment, products, discounts, sms) = CreateUseCase();
        orders.Setup(x => x.GetOrderByAutority("AUTH")).ReturnsAsync(order);
        payment.Setup(x => x.VerifyGatewayPayment("AUTH", 100, "Zarinpal", null, false))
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
        payment.Setup(x => x.VerifyGatewayPayment("AUTH", 100, "Zarinpal", null, false))
            .ReturnsAsync(() => new PaymentFinalResponse { data = new() { code = 100, ref_id = "REF-1" } });
        orders.SetupSequence(x => x.TryMarkPaid("AUTH", 100, "REF-1", It.IsAny<DateTime>()))
            .ReturnsAsync(true).ReturnsAsync(false);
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
        var transactions = new Mock<IPaymentTransactionService>();
        var unitOfWork = new Mock<IPaymentUnitOfWork>();
        unitOfWork.Setup(x => x.ExecuteAsync(It.IsAny<Func<Task<bool>>>())).Returns((Func<Task<bool>> operation) => operation());
        return (new ShopPaymentUseCase(orders.Object, payment.Object, products.Object, discounts.Object, users.Object, sms.Object, transactions.Object, unitOfWork.Object),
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
        var transactions = new Mock<IPaymentTransactionService>();
        var unitOfWork = new Mock<IPaymentUnitOfWork>();
        unitOfWork.Setup(x => x.ExecuteAsync(It.IsAny<Func<Task<bool>>>())).Returns((Func<Task<bool>> operation) => operation());
        return (new ShopPaymentUseCase(orders.Object, payment.Object, products.Object, discounts.Object, users.Object, sms.Object, transactions.Object, unitOfWork.Object),
            orders, payment, products, discounts, users, sms);
    }
}
