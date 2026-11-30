using Domain.Dr;
using Application.Sms;

namespace Application.Dr;

public sealed class SendDietService : ISendDietService
{
    private readonly ISendDietRepository _repository;
    private readonly IUserDietService _userDiets;
    private readonly ISms _sms;
    public SendDietService(ISendDietRepository repository, IUserDietService userDiets, ISms sms)
    {
        _repository = repository;
        _userDiets = userDiets;
        _sms = sms;
    }
    public Task<bool> InsertSendDiet(SendDiet sendDiet) => _repository.InsertAsync(sendDiet);
    public Task<bool> UpdateSendDiet(SendDiet sendDiet) => _repository.UpdateAsync(sendDiet);
    public Task<SendDiet?> GetSendDietByUserDietId(int UserDietId) => _repository.GetByUserDietAsync(UserDietId);
    public Task<SendDiet?> GetSendDietByUserDietIdAndUserId(int UserDietId, int UserId) => _repository.GetByUserAndDietAsync(UserDietId, UserId);
    public async Task<SendDietToUserResult> SendToUserAsync(SendDiet sendDiet)
    {
        var userDiet = await _userDiets.GetUserDietById(sendDiet.UserDietId);
        if (userDiet?.User == null) return new(SendDietToUserOutcome.UserDietNotFound);
        var existing = await GetSendDietByUserDietId(sendDiet.UserDietId);
        bool saved;
        if (existing is null)
            saved = await InsertSendDiet(sendDiet);
        else
        {
            existing.Descript = sendDiet.Descript;
            saved = await UpdateSendDiet(existing);
        }
        if (!saved || !await _userDiets.UpdateToSend(sendDiet.UserDietId)) return new(SendDietToUserOutcome.SaveFailed);
        await _sms.UserAlarm(userDiet.User.UserName, 503720, userDiet.User.FullName);
        return new(SendDietToUserOutcome.Sent);
    }
}
