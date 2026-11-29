using Domain.Payment;
using Domain.Shop;

namespace Application.Shop;

public interface ICompleteShopPaymentUseCase
{
    Task<ShopPaymentCompletionResult> Execute(string authority);
}

public sealed record ShopPaymentCompletionResult(
    Order? Order,
    PaymentFinalResponse? Payment,
    bool PaymentSucceeded,
    bool FulfillmentClaimed);
