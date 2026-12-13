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
    Task<ShopPaymentCompletionResult> CompleteAsync(string authority, string? gatewayReference = null);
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
    private readonly IPaymentTransactionService? _paymentTransactions;
    private readonly IPaymentUnitOfWork? _unitOfWork;

    public ShopPaymentUseCase(IOrderService orders, IPayment payment, IProductService products,
        IDiscountService discounts, IUserService users, ISms sms,
        IPaymentTransactionService? paymentTransactions = null, IPaymentUnitOfWork? unitOfWork = null)
    {
        _orders = orders;
        _payment = payment;
        _products = products;
        _discounts = discounts;
        _users = users;
        _sms = sms;
        _paymentTransactions = paymentTransactions;
        _unitOfWork = unitOfWork;
    }

    public async Task<PaymentFirstResponse?> StartAsync(int orderId, string? mobile, string referrer)
    {
        var order = await _orders.GetOrderById(orderId);
        if (order is null) return null;

        var payment = await _payment.FirstRequestPayment(order.Id, (int)order.TotalAmount, CallbackUrl,
            "خرید اقلام", string.Empty, mobile ?? string.Empty, StoreType.Shop, false, referrer);
        if (payment.data is null) return payment;

        if (_paymentTransactions is null || _unitOfWork is null)
            throw new InvalidOperationException("زیرساخت ثبت تراکنش پرداخت ثبت نشده است.");
        var saved = await _unitOfWork.ExecuteAsync(async () =>
        {
            if (!await _orders.UpdateToFirstPay(order.Id, payment.data.authority)) return false;
            await _paymentTransactions.AddAsync(new PaymentTransaction
            {
                OrderType = PaymentOrderType.Shop,
                OrderId = order.Id,
                Gateway = payment.gateway ?? "Zarinpal",
                Amount = order.TotalAmount,
                GatewayToken = payment.data.authority,
                Status = PaymentTransactionStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            });
            return true;
        });
        if (!saved) return GatewayFailure("ثبت درخواست پرداخت برای سفارش انجام نشد.");
        return payment;
    }

    public async Task<ShopPaymentCompletionResult> CompleteAsync(string authority, string? gatewayReference = null)
    {
        var order = await _orders.GetOrderByAutority(authority);
        if (order is null) return new(null, null, false, false);

        // Compatibility for callers built with the previous constructor; production DI supplies both collaborators.
        if (_paymentTransactions is null || _unitOfWork is null)
            return await CompleteLegacyAsync(authority, order);

        var transaction = await _paymentTransactions.GetByOrderAndGatewayTokenAsync(PaymentOrderType.Shop, order.Id, authority);
        if (transaction is not null && transaction.Amount != (int)order.TotalAmount)
            return new(order, GatewayFailureResponse("مبلغ تراکنش با سفارش هم‌خوانی ندارد."), false, false);

        var gateway = transaction?.Gateway ?? "Zarinpal";
        var payment = await _payment.VerifyGatewayPayment(authority, (int)order.TotalAmount, gateway, gatewayReference);
        var succeeded = IsPaymentSuccessful(payment);
        if (!succeeded) return new(order, payment, false, false);

        var claimed = await _unitOfWork.ExecuteAsync(async () =>
        {
            var paidAt = DateTime.UtcNow;
            var wasPaid = await _orders.TryMarkPaid(authority, (int)order.TotalAmount, payment!.data!.ref_id, paidAt);
            if (!wasPaid) return false;

            if (transaction is not null &&
                !await _paymentTransactions.MarkVerifiedAsync(transaction.Id, payment.data.ref_id, paidAt))
                throw new InvalidOperationException("ثبت نتیجهٔ تأیید پرداخت انجام نشد.");
            await ApplyFulfillmentEffects(order);
            return true;
        });

        payment!.FulfillmentClaimed = claimed;
        if (!claimed) return new(order, payment, true, false);
        return await CompleteSuccessfulPaymentAsync(order, payment);
    }

    private async Task<ShopPaymentCompletionResult> CompleteLegacyAsync(string authority, Domain.Shop.Order order)
    {
        var payment = await _payment.VerifyPayment(authority, (int)order.TotalAmount, StoreType.Shop, false,
            () => ApplyFulfillmentEffects(order));
        var succeeded = IsPaymentSuccessful(payment);
        if (!succeeded || !payment!.FulfillmentClaimed)
            return new(order, payment, succeeded, false);
        return await CompleteSuccessfulPaymentAsync(order, payment);
    }

    private async Task ApplyFulfillmentEffects(Domain.Shop.Order order)
    {
        var firstItem = order.OrderItems?.FirstOrDefault();
        if (firstItem is not null) await _products.DeactivateBatchAsync(firstItem.ProductBatchId);
        await _discounts.DeactiveCode(order.Id);
    }

    private async Task<ShopPaymentCompletionResult> CompleteSuccessfulPaymentAsync(Domain.Shop.Order order,
        PaymentFinalResponse payment)
    {
        var user = await _users.GetUserByUserId(order.UserId);
        if (user is not null)
        {
            if (order.DeliveryMethod == DeliveryMethod.AloPeyk)
                await _sms.PaymentSucessProductAloPeyk(user.UserName, 1466231, ".", user.FullName, payment.data!.ref_id);
            else
                await _sms.PaymentSucessProductPost(user.UserName, 1466231, ".", user.FullName, payment.data!.ref_id);
            await _sms.AdminAlarmProduct(AdminMobile, 1466233, order.Id.ToString(), user.FullName);
        }
        return new(order, payment, true, true);
    }

    private static bool IsPaymentSuccessful(PaymentFinalResponse? payment) =>
        payment?.Error is null && payment?.data is not null && payment.data.code is 100 or 101;

    private static PaymentFirstResponse GatewayFailure(string message) =>
        new() { Error = new PaymentFirstResponse.Errors { code = -1, message = message } };

    private static PaymentFinalResponse GatewayFailureResponse(string message) =>
        new() { Error = new PaymentFinalResponse.Errors { code = -1, message = message } };
}

public sealed record ShopPaymentCompletionResult(Domain.Shop.Order? Order, PaymentFinalResponse? Payment,
    bool PaymentSucceeded, bool FulfillmentClaimed);
