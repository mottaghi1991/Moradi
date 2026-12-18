using Application.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Dr;

public sealed class DietRepository : IDietRepository
{
    private readonly MyContext _context;
    private readonly IMemoryCache _cache;

    public DietRepository(MyContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private const string ActiveDietsCacheKey = "public-active-diets";

    public async Task<IReadOnlyList<Diet>> GetAllAsync(bool? active = null)
    {
        if (active == true && _cache.TryGetValue(ActiveDietsCacheKey, out IReadOnlyList<Diet>? cachedDiets))
            return cachedDiets ?? Array.Empty<Diet>();

        var query = _context.Diets.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(x => x.Status == active.Value);
        var diets = await query.ToListAsync();
        if (active == true)
            _cache.Set(ActiveDietsCacheKey, diets, TimeSpan.FromMinutes(2));
        return diets;
    }
    public Task<Diet?> GetByIdAsync(int id) => _context.Diets.FirstOrDefaultAsync(x => x.Id == id);
    public async Task<IReadOnlyList<Diet>> GetByIdsAsync(IEnumerable<int> ids) 
    {
        var keys = ids.ToArray(); 
        return await _context.Diets.AsNoTracking().Where(x => keys.Contains(x.Id)).ToListAsync(); 
    }
    public async Task<bool> InsertAsync(Diet diet)
    {
        _context.Diets.Add(diet);
        var saved = await _context.SaveChangesAsync() > 0;
        if (saved) _cache.Remove(ActiveDietsCacheKey);
        return saved;
    }
    public async Task<bool> UpdateAsync(Diet diet)
    {
        var existing = await _context.Diets.FindAsync(diet.Id);
        if (existing is null) return false;
        _context.Entry(existing).CurrentValues.SetValues(diet);
        var saved = await _context.SaveChangesAsync() > 0;
        if (saved) _cache.Remove(ActiveDietsCacheKey);
        return saved;
    }
    public async Task<bool?> ToggleStatusAsync(int dietId)
    {
        var diet = await _context.Diets.FirstOrDefaultAsync(x => x.Id == dietId);
        if (diet is null) return null;

        diet.Status = !diet.Status;
        if (await _context.SaveChangesAsync() <= 0) return null;

        _cache.Remove(ActiveDietsCacheKey);
        return diet.Status;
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
