using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Domain.Dr;

namespace Application.Dr;

public sealed class QuestionService : IQuestion
{
    private readonly IQuestionRepository _repository;
    private readonly IUserAnswer _answers;
    public QuestionService(IQuestionRepository repository, IUserAnswer answers) { _repository = repository; _answers = answers; }
    public async Task<IEnumerable<Question>> GetAllAsync() => await _repository.GetAllAsync();
    public async Task<IEnumerable<DietQuestion>> GetDietQuestionByDietIdAsync(int DietId, bool FirstForm) => await _repository.GetDietQuestionsAsync(DietId, FirstForm);
    public async Task<IEnumerable<Question>> GetQuestionByDietIdAsync(int DietId, bool FirstForm) => await _repository.GetQuestionsForDietAsync(DietId, FirstForm);
    public Task<bool> BulkDeleteDietQuestion(IEnumerable<DietQuestion> dietquestions) => _repository.DeleteDietQuestionsAsync(dietquestions);
    public Task<bool> BulkInsertDietQuestion(IEnumerable<DietQuestion> dietquestions) => _repository.InsertDietQuestionsAsync(dietquestions);
    public async Task<IEnumerable<QuestionWithUserAnswerVm>> GetQuestionWithAnswerOfUser(int UserId)
    {
        var questions = await _repository.GetAllAsync();
        var answers = await _answers.GetAnswerOfUser(UserId);
        return questions.Select(q => new QuestionWithUserAnswerVm { QuestionId = q.Id, QuestionText = q.Name, UserAnswer = answers.FirstOrDefault(a => a.QuestionId == q.Id)?.Answer }).ToList();
    }
}
