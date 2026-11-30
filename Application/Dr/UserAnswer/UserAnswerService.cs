using Application.Legacy.Dto.ViewModel.Dr;
using Domain.Dr;

namespace Application.Dr;

public sealed class UserAnswerService : IUserAnswerService
{
    private readonly IUserAnswerRepository _repository;
    public UserAnswerService(IUserAnswerRepository repository) => _repository = repository;
    public Task<bool> BulkInsertUserAnswer(List<UserAnswer> userAnswers) => _repository.InsertManyAsync(userAnswers);
    public async Task<IEnumerable<UserAnswer>> GetAnswerOfUser(int userId) => await _repository.GetByUserAsync(userId);
    public Task<string?> getNameFiel(int userid, int UserDIetId) => _repository.GetNameFieldAsync(userid, UserDIetId);
    public async Task<IEnumerable<ShowUserAnswerVM>> GetUserAnswerByUserIdAndUserDietId(int UserId, int UserDietId) => await _repository.GetForUserDietAsync(UserId, UserDietId);
    public Task<bool> ClearAnswerAsync(int userId, int userDietId, int questionId) =>
        _repository.ClearAnswerAsync(userId, userDietId, questionId);
}
