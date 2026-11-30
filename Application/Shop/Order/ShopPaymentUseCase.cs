using Application.Legacy.Enums;
using Application.Payment;
using Application.Sms;
using Application.Users;
using Domain;
using Domain.Payment;

namespace Application.Shop;

public interface IShopPaymentUseCase
{
    Task<PaymentFirstResponse?> StartAsync(int orderId, string? mobile, string referrer);
    Task<ShopPaymentCompletionResult> CompleteAsync(string authority);
}

public sealed class ShopPaymentUseCase : IShopPaymentUseCase
{
    private const string CallbackUrl = "https://drmoradi-diet.com/UserPanel/Shop/verify";
    private const string AdminMobile = "09128390869";
    private readonly IOrderService _orders;
    private readonly IPayment _payment;
    private readonly IProductService _products;
    private readonly IDiscountService _discounts;
    private readonly IUserService _users;
    private readonly ISms _sms;

    public ShopPaymentUseCase(IOrderService orders, IPayment payment, IProductService products,
        IDiscountService discounts, IUserService users, ISms sms)
    { _orders = orders; _payment = payment; _products = products; _discounts = discounts; _users = users; _sms = sms; }

    public async Task<PaymentFirstResponse?> StartAsync(int orderId, string? mobile, string referrer)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order is null) return null;
        return await _payment.FirstRequestPayment(order.Id, (int)order.TotalAmount, CallbackUrl,
            "خرید اقلام", string.Empty, mobile ?? string.Empty, StoreType.Shop, false, referrer);
    }

    public async Task<ShopPaymentCompletionResult> CompleteAsync(string authority)
    {
        var order = await _orders.GetOrderByAutority(authority);
        if (order is null) return new(null, null, false, false);
        var payment = await _payment.VerifyPayment(authority, (int)order.TotalAmount, StoreType.Shop, false);
        var succeeded = payment?.Error is null && payment?.data is not null && payment.data.code is 100 or 101;
        if (!succeeded || !payment!.FulfillmentClaimed) return new(order, payment, succeeded, false);
        var firstItem = order.OrderItems?.FirstOrDefault();
        if (firstItem is not null) await _products.DeactivateBatchAsync(firstItem.ProductBatchId);
        await _discounts.DeactiveCode(order.Id);
        var user = await _users.GetUserByUserId(order.UserId);
        if (user is not null)
        {
            if (order.DeliveryMethod == DeliveryMethod.AloPeyk)
                await _sms.PaymentSucessProductAloPeyk(user.UserName, 1466231, ".", user.FullName, payment!.data!.ref_id);
            else
                await _sms.PaymentSucessProductPost(user.UserName, 1466231, ".", user.FullName, payment!.data!.ref_id);
            await _sms.AdminAlarmProduct(AdminMobile, 1466233, order.Id.ToString(), user.FullName);
        }
        return new(order, payment, true, true);
    }
}

public sealed record ShopPaymentCompletionResult(Domain.Shop.Order? Order, PaymentFinalResponse? Payment,
    bool PaymentSucceeded, bool FulfillmentClaimed);
