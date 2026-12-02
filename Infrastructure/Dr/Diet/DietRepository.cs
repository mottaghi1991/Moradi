using Application.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class DietRepository : IDietRepository
{
    private readonly MyContext _context;
    public DietRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Diet>> GetAllAsync(bool? active = null)
    {
        var query = _context.Diets.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(x => x.Status == active.Value);
        return await query.ToListAsync();
    }
    public Task<Diet?> GetByIdAsync(int id) => _context.Diets.FirstOrDefaultAsync(x => x.Id == id);
    public async Task<IReadOnlyList<Diet>> GetByIdsAsync(IEnumerable<int> ids) { var keys = ids.ToArray(); return await _context.Diets.AsNoTracking().Where(x => keys.Contains(x.Id)).ToListAsync(); }
    public async Task<bool> InsertAsync(Diet diet) { _context.Diets.Add(diet); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> UpdateAsync(Diet diet)
    {
        var existing = await _context.Diets.FindAsync(diet.Id);
        if (existing is null) return false;
        _context.Entry(existing).CurrentValues.SetValues(diet);
        return await _context.SaveChangesAsync() > 0;
    }
    public async Task<bool> ReplaceQuestionsAsync(int dietId, IReadOnlyCollection<int> questionIds, bool firstForm)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var old = await _context.DietQuestions.Include(x => x.Question).Where(x => x.DietId == dietId && x.Question.FirstForm == firstForm).ToListAsync();
            _context.DietQuestions.RemoveRange(old);
            _context.DietQuestions.AddRange(questionIds.Select(id => new DietQuestion { DietId = dietId, QuestionId = id }));
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            return false;
        }
    }
}
