using Domain.Dr;

namespace Application.Dr;

public sealed class SendDietService : ISendDiet
{
    private readonly ISendDietRepository _repository;
    public SendDietService(ISendDietRepository repository) => _repository = repository;
    public Task<bool> InsertSendDiet(SendDiet sendDiet) => _repository.InsertAsync(sendDiet);
    public Task<bool> UpdateSendDiet(SendDiet sendDiet) => _repository.UpdateAsync(sendDiet);
    public Task<SendDiet?> GetSendDietByUserDietId(int UserDietId) => _repository.GetByUserDietAsync(UserDietId);
    public Task<SendDiet?> GetSendDietByUserDietIdAndUserId(int UserDietId, int UserId) => _repository.GetByUserAndDietAsync(UserDietId, UserId);
}
