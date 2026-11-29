using Application.Payment;
using Application.Legacy.Enums;
using Application.Sms;
using Application.Users;
using Domain;
using Domain.Payment;

namespace Application.Shop;

public sealed class CompleteShopPaymentUseCase : ICompleteShopPaymentUseCase
{
    private const string AdminMobile = "09128390869";
    private readonly IOrder _order;
    private readonly IPayment _payment;
    private readonly IProduct _product;
    private readonly IDiscount _discount;
    private readonly IUser _user;
    private readonly ISms _sms;

    public CompleteShopPaymentUseCase(
        IOrder order,
        IPayment payment,
        IProduct product,
        IDiscount discount,
        IUser user,
        ISms sms)
    {
        _order = order;
        _payment = payment;
        _product = product;
        _discount = discount;
        _user = user;
        _sms = sms;
    }

    public async Task<ShopPaymentCompletionResult> Execute(string authority)
    {
        var order = await _order.GetOrderByAutority(authority);
        if (order == null)
            return new(null, null, false, false);

        var payment = await _payment.VerifyPayment(authority, (int)order.TotalAmount, StoreType.Shop, false);
        var paymentSucceeded = payment?.Error == null && payment?.data != null &&
                               payment.data.code is 100 or 101;
        if (!paymentSucceeded || !payment!.FulfillmentClaimed)
            return new(order, payment, paymentSucceeded, false);

        var firstOrderItem = order.OrderItems?.FirstOrDefault();
        if (firstOrderItem != null)
            await _product.deActiveBatch(firstOrderItem.ProductBatchId);

        await _discount.DeactiveCode(order.Id);

        var user = await _user.GetUserByUserId(order.UserId);
        if (user != null)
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
