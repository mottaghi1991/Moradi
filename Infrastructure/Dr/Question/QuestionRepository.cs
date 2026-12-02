using Application.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class QuestionRepository : IQuestionRepository
{
    private readonly MyContext _context;
    public QuestionRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Question>> GetAllAsync() => await _context.Questions.AsNoTracking().ToListAsync();
    public async Task<IReadOnlyList<DietQuestion>> GetDietQuestionsAsync(int dietId, bool firstForm) => await _context.DietQuestions
        .Where(x => x.Diet.Id == dietId && x.Question.FirstForm == firstForm).Include(x => x.Diet).ToListAsync();
    public async Task<IReadOnlyList<Question>> GetQuestionsForDietAsync(int dietId, bool firstForm) => await _context.Questions
        .Include(x => x.DietQuestions).Where(x => x.DietQuestions.Any(dq => dq.DietId == dietId && dq.Question.FirstForm == firstForm)).ToListAsync();
    public async Task<bool> DeleteDietQuestionsAsync(IEnumerable<DietQuestion> items) { _context.DietQuestions.RemoveRange(items); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> InsertDietQuestionsAsync(IEnumerable<DietQuestion> items) { _context.DietQuestions.AddRange(items); return await _context.SaveChangesAsync() > 0; }
}
