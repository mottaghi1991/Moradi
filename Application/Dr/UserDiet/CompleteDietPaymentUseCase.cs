using Application.Legacy.Enums;
using Application.Payment;
using Application.Sms;
using Application.Users;
using Domain.Dr;

namespace Application.Dr;

public sealed class CompleteDietPaymentUseCase : ICompleteDietPaymentUseCase
{
    private const string AdminMobile = "09128390869";
    private readonly IUserDiet _userDiet;
    private readonly IPayment _payment;
    private readonly IUser _user;
    private readonly ISms _sms;

    public CompleteDietPaymentUseCase(IUserDiet userDiet, IPayment payment, IUser user, ISms sms)
    {
        _userDiet = userDiet;
        _payment = payment;
        _user = user;
        _sms = sms;
    }

    public async Task<DietPaymentCompletionResult> ExecuteAsync(string authority)
    {
        var matchingDiet = await _userDiet.GetUserDietByAuthority(authority);
        if (matchingDiet == null)
            return new(null, null, false, false);

        var diet = await _userDiet.GetUserDietById(matchingDiet.Id);
        if (diet == null)
            return new(null, null, false, false);

        var payment = await _payment.VerifyPayment(authority, (int)diet.Amount, StoreType.Diet, false);
        var paymentSucceeded = payment?.Error == null && payment?.data != null && payment.data.code is 100 or 101;
        if (!paymentSucceeded || !payment!.FulfillmentClaimed)
            return new(diet, payment, paymentSucceeded, false);

        var user = await _user.GetUserByUserId(diet.UserId);
        if (user != null)
        {
            await _sms.PaymentSucess(user.UserName, 502848, payment!.data!.ref_id);
            await _sms.AdminAlarm(AdminMobile, 502847, diet.Id.ToString(), user.FullName);
        }

        return new(diet, payment, true, true);
    }
}
