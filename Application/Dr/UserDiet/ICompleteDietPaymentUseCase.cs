using Domain.Dr;
using Domain.Payment;

namespace Application.Dr;

public interface ICompleteDietPaymentUseCase
{
    Task<DietPaymentCompletionResult> ExecuteAsync(string authority);
}

public sealed record DietPaymentCompletionResult(
    UserDiet? UserDiet,
    PaymentFinalResponse? Payment,
    bool PaymentSucceeded,
    bool FulfillmentClaimed);
