using Domain.Payment;

namespace Application.Dr;

public interface IStartDietPaymentUseCase
{
    Task<DietPaymentStartResult> StartAsync(int userDietId, int userId);
    Task<DietPaymentStartResult> CreatePaymentAsync(int userDietId, int userId, string? mobile, string referrer);
}

public enum DietPaymentStartOutcome
{
    Started,
    NotFoundOrNotOwned,
    NotPayable,
    Expired,
    GatewayFailed
}

public sealed record DietPaymentStartResult(DietPaymentStartOutcome Outcome, PaymentFirstResponse? Payment = null);
