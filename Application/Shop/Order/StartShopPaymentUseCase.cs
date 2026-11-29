using Application.Legacy.Enums;
using Application.Payment;
using Domain.Payment;

namespace Application.Shop;

public sealed class StartShopPaymentUseCase : IStartShopPaymentUseCase
{
    private const string CallbackUrl = "https://drmoradi-diet.com/UserPanel/Shop/verify";
    private readonly IOrder _order;
    private readonly IPayment _payment;

    public StartShopPaymentUseCase(IOrder order, IPayment payment)
    {
        _order = order;
        _payment = payment;
    }

    public async Task<PaymentFirstResponse?> Execute(int orderId, string? mobile, string referrer)
    {
        var order = await _order.GetOrderById(orderId);
        if (order == null)
            return null;

        return await _payment.FirstRequestPayment(
            order.Id,
            (int)order.TotalAmount,
            CallbackUrl,
            "خرید اقلام",
            string.Empty,
            mobile ?? string.Empty,
            StoreType.Shop,
            false,
            referrer);
    }
}
