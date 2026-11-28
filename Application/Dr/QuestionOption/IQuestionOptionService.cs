using Domain.Dr;

namespace Application.Dr;

public interface IQuestionOptionService
{
    Task<IReadOnlyList<QuestionOption>> GetByQuestionIdAsync(int questionId);
}
