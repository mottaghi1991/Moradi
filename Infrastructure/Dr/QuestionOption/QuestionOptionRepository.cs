using Application.Dr;
using Data;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class QuestionOptionRepository : IQuestionOptionRepository
{
    private readonly MyContext _context;

    public QuestionOptionRepository(MyContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<QuestionOption>> GetByQuestionIdAsync(int questionId)
    {
        return await _context.questionOptions
            .AsNoTracking()
            .Where(option => option.QuestionId == questionId)
            .ToListAsync();
    }
}
