using Domain.Dr;

namespace Application.Dr;

public sealed class QuestionService : IQuestionService
{
    private readonly IQuestionRepository _repository;
    public QuestionService(IQuestionRepository repository) { _repository = repository; }
    public async Task<IEnumerable<Question>> GetAllAsync() => await _repository.GetAllAsync();
    public async Task<IEnumerable<DietQuestion>> GetDietQuestionByDietIdAsync(int DietId, bool FirstForm) => await _repository.GetDietQuestionsAsync(DietId, FirstForm);
    public async Task<IEnumerable<Question>> GetQuestionByDietIdAsync(int DietId, bool FirstForm) => await _repository.GetQuestionsForDietAsync(DietId, FirstForm);
    public Task<bool> BulkDeleteDietQuestion(IEnumerable<DietQuestion> dietquestions) => _repository.DeleteDietQuestionsAsync(dietquestions);
    public Task<bool> BulkInsertDietQuestion(IEnumerable<DietQuestion> dietquestions) => _repository.InsertDietQuestionsAsync(dietquestions);
}
