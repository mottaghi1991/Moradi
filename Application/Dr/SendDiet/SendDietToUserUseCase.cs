using Application.Sms;

namespace Application.Dr;

public sealed class SendDietToUserUseCase : ISendDietToUserUseCase
{
    private readonly IUserDiet _userDiets;
    private readonly ISendDiet _sendDiets;
    private readonly ISms _sms;

    public SendDietToUserUseCase(IUserDiet userDiets, ISendDiet sendDiets, ISms sms)
    {
        _userDiets = userDiets;
        _sendDiets = sendDiets;
        _sms = sms;
    }

    public async Task<SendDietToUserResult> Execute(Domain.Dr.SendDiet sendDiet)
    {
        var userDiet = await _userDiets.GetUserDietById(sendDiet.UserDietId);
        if (userDiet?.User == null)
            return new(SendDietToUserOutcome.UserDietNotFound);

        var existing = await _sendDiets.GetSendDietByUserDietId(sendDiet.UserDietId);
        var saved = existing == null
            ? await _sendDiets.InsertSendDiet(sendDiet)
            : await UpdateExisting(existing, sendDiet.Descript);

        if (!saved)
            return new(SendDietToUserOutcome.SaveFailed);

        if (!await _userDiets.UpdateToSend(sendDiet.UserDietId))
            return new(SendDietToUserOutcome.SaveFailed);

        await _sms.UserAlarm(userDiet.User.UserName, 503720, userDiet.User.FullName);
        return new(SendDietToUserOutcome.Sent);
    }

    private Task<bool> UpdateExisting(Domain.Dr.SendDiet existing, string description)
    {
        existing.Descript = description;
        return _sendDiets.UpdateSendDiet(existing);
    }
}
