using Domain.Payment;

namespace Application.Shop;

public interface IStartShopPaymentUseCase
{
    Task<PaymentFirstResponse?> Execute(int orderId, string? mobile, string referrer);
}
