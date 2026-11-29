using Application.Legacy.Enums;
using Application.Payment;
using Domain;
using Domain.Payment;

namespace Application.Dr;

public sealed class StartDietPaymentUseCase : IStartDietPaymentUseCase
{
    private static readonly TimeSpan PaymentWindow = TimeSpan.FromHours(48);
    private const string CallbackUrl = "https://drmoradi-diet.com/UserPanel/UserPanel/verify";
    private readonly IUserDiet _userDiet;
    private readonly IPayment _payment;

    public StartDietPaymentUseCase(IUserDiet userDiet, IPayment payment)
    {
        _userDiet = userDiet;
        _payment = payment;
    }

    public async Task<DietPaymentStartResult> StartAsync(int userDietId, int userId)
    {
        var (outcome, _) = await ValidateAsync(userDietId, userId);
        return new(outcome);
    }

    public async Task<DietPaymentStartResult> CreatePaymentAsync(int userDietId, int userId, string? mobile, string referrer)
    {
        var (outcome, diet) = await ValidateAsync(userDietId, userId);
        if (outcome != DietPaymentStartOutcome.Started || diet == null)
            return new(outcome);

        var payment = await _payment.FirstRequestPayment(
            userDietId,
            (int)diet.Amount,
            CallbackUrl,
            diet.diet?.Name ?? string.Empty,
            string.Empty,
            mobile ?? string.Empty,
            StoreType.Diet,
            false,
            referrer);

        return payment?.data != null
            ? new(DietPaymentStartOutcome.Started, payment)
            : new(DietPaymentStartOutcome.GatewayFailed, payment);
    }

    private async Task<(DietPaymentStartOutcome Outcome, Domain.Dr.UserDiet? Diet)> ValidateAsync(int userDietId, int userId)
    {
        var diet = await _userDiet.GetUserDietById(userDietId);
        if (diet == null || diet.UserId != userId)
            return (DietPaymentStartOutcome.NotFoundOrNotOwned, null);
        if (diet.Status != UserDietstatus.FillForm)
            return (DietPaymentStartOutcome.NotPayable, diet);
        if (diet.CreateAt <= DateTime.UtcNow.Subtract(PaymentWindow))
            return (DietPaymentStartOutcome.Expired, diet);

        return (DietPaymentStartOutcome.Started, diet);
    }
}
