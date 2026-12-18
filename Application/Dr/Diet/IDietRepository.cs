using Domain.Dr;

namespace Application.Dr;

public interface IDietRepository
{
    Task<IReadOnlyList<Diet>> GetAllAsync(bool? active = null);
    Task<Diet?> GetByIdAsync(int id);
    Task<IReadOnlyList<Diet>> GetByIdsAsync(IEnumerable<int> ids);
    Task<bool> InsertAsync(Diet diet);
    Task<bool> UpdateAsync(Diet diet);
    Task<bool?> ToggleStatusAsync(int dietId);
    Task<bool> ReplaceQuestionsAsync(int dietId, IReadOnlyCollection<int> questionIds, bool firstForm);
}
