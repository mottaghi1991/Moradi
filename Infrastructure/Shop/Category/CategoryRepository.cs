using Application.Shop;
using Data;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly MyContext _context;
    public CategoryRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Category>> GetAllAsync(bool? active = null)
    {
        var query = _context.Categories.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(x => x.IsActive == active.Value);
        return await query.ToListAsync();
    }
    public Task<Category?> GetByIdAsync(int id) => _context.Categories.FirstOrDefaultAsync(x => x.Id == id);
    public async Task<Category> InsertAsync(Category category) { _context.Categories.Add(category); await _context.SaveChangesAsync(); return category; }
    public async Task<Category> UpdateAsync(Category category) { _context.Categories.Update(category); await _context.SaveChangesAsync(); return category; }
    public async Task<bool> SoftDeleteAsync(int id, DateTime deletedAt)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (category is null) return false;
        category.IsDeleted = true;
        category.DeleteTime = deletedAt;
        return await _context.SaveChangesAsync() > 0;
    }
    public async Task<IReadOnlyList<ProductCategory>> GetProductCategoriesAsync(int productId) => await _context.ProductCategories
        .AsNoTracking().Where(x => x.ProductId == productId).Include(x => x.Product).Include(x => x.Category).ToListAsync();
    public async Task<bool> InsertProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items) { _context.ProductCategories.AddRange(items); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> DeleteProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items) { _context.ProductCategories.RemoveRange(items); return await _context.SaveChangesAsync() > 0; }
}
