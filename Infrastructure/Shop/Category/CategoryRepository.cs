using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Shop;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly MyContext _context;
    private readonly IMemoryCache _cache;

    public CategoryRepository(MyContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private const string ActiveCategoriesCacheKey = "public-active-categories";

    public async Task<IReadOnlyList<Category>> GetAllAsync(bool? active = null)
    {
        if (active == true && _cache.TryGetValue(ActiveCategoriesCacheKey, out IReadOnlyList<Category>? cachedCategories))
            return cachedCategories ?? Array.Empty<Category>();

        var query = _context.Categories.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(x => x.IsActive == active.Value);
        var categories = await query.ToListAsync();
        if (active == true)
            _cache.Set(ActiveCategoriesCacheKey, categories, TimeSpan.FromMinutes(2));
        return categories;
    }
    public Task<Category?> GetByIdAsync(int id) => _context.Categories.FirstOrDefaultAsync(x => x.Id == id);
    public async Task<Category> InsertAsync(Category category)
    {
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        _cache.Remove(ActiveCategoriesCacheKey);
        return category;
    }

    public async Task<Category> UpdateAsync(Category category)
    {
        _context.Categories.Update(category);
        await _context.SaveChangesAsync();
        _cache.Remove(ActiveCategoriesCacheKey);
        return category;
    }
    public async Task<bool> SoftDeleteAsync(int id, DateTime deletedAt)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (category is null) return false;
        category.IsDeleted = true;
        category.DeleteTime = deletedAt;
        var saved = await _context.SaveChangesAsync() > 0;
        if (saved) _cache.Remove(ActiveCategoriesCacheKey);
        return saved;
    }
    public async Task<IReadOnlyList<ProductCategory>> GetProductCategoriesAsync(int productId) => await _context.ProductCategories
        .AsNoTracking().Where(x => x.ProductId == productId).Include(x => x.Product).Include(x => x.Category).ToListAsync();
    public async Task<bool> InsertProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items) { _context.ProductCategories.AddRange(items); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> DeleteProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items) { _context.ProductCategories.RemoveRange(items); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> ReplaceProductCategoriesAsync(int productId, IReadOnlyCollection<ProductCategory> replacement)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            await _context.ProductCategories.Where(item => item.ProductId == productId).ExecuteDeleteAsync();
            if (replacement.Count > 0)
                await _context.ProductCategories.AddRangeAsync(replacement);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            return false;
        }
    }
}
