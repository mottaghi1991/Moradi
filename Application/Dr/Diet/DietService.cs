using Domain.Dr;

namespace Application.Dr;

public sealed class DietService : IDietService
{
    private readonly IDietRepository _repository;
    public DietService(IDietRepository repository) => _repository = repository;
    public async Task<IEnumerable<Diet>> GetAllAsync() => await _repository.GetAllAsync();
    public async Task<IEnumerable<Diet>> GetAllByActiveAsync(bool active) => await _repository.GetAllAsync(active);
    public Task<Diet?> GetDietById(int DietId) => _repository.GetByIdAsync(DietId);
    public async Task<IEnumerable<Diet>> GetDietByIds(IEnumerable<int> DietIds) => await _repository.GetByIdsAsync(DietIds);
    public Task<bool> InsertAsync(Diet diet) => _repository.InsertAsync(diet);
    public Task<bool> UpdateAsync(Diet diet) => _repository.UpdateAsync(diet);
    public Task<bool?> ToggleStatusAsync(int dietId) => _repository.ToggleStatusAsync(dietId);
    public Task<bool> UpdateDietQuestionsAsync(int DietId, List<int> QuestionList, bool FirstForm = false) => _repository.ReplaceQuestionsAsync(DietId, QuestionList, FirstForm);
}
