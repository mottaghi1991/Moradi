using Application.Legacy.Dto.ViewModel.Dr;
using Domain.Dr;

namespace Application.Dr;

public interface IUserAnswerRepository
{
    Task<bool> InsertManyAsync(IReadOnlyCollection<UserAnswer> answers);
    Task<IReadOnlyList<UserAnswer>> GetByUserAsync(int userId);
    Task<string?> GetNameFieldAsync(int userId, int userDietId);
    Task<IReadOnlyList<ShowUserAnswerVM>> GetForUserDietAsync(int userId, int userDietId);
    Task<bool> ClearAnswerAsync(int userId, int userDietId, int questionId);
}
