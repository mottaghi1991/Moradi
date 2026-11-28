using Domain.Dr;

namespace Application.Dr;

public interface IQuestionRepository
{
    Task<IReadOnlyList<Question>> GetAllAsync();
    Task<IReadOnlyList<DietQuestion>> GetDietQuestionsAsync(int dietId, bool firstForm);
    Task<IReadOnlyList<Question>> GetQuestionsForDietAsync(int dietId, bool firstForm);
    Task<bool> DeleteDietQuestionsAsync(IEnumerable<DietQuestion> items);
    Task<bool> InsertDietQuestionsAsync(IEnumerable<DietQuestion> items);
}
