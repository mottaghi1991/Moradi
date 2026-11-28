using Domain.Dr;

namespace Application.Dr;

public interface IQuestionOptionRepository
{
    Task<IReadOnlyList<QuestionOption>> GetByQuestionIdAsync(int questionId);
}
