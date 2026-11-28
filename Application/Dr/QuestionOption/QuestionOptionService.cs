using Domain.Dr;

namespace Application.Dr;

public sealed class QuestionOptionService : IQuestionOptionService
{
    private readonly IQuestionOptionRepository _repository;

    public QuestionOptionService(IQuestionOptionRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<QuestionOption>> GetByQuestionIdAsync(int questionId) =>
        _repository.GetByQuestionIdAsync(questionId);
}
