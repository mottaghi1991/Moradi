using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class ProductRepository : IProductRepository
{
    private readonly MyContext _context;
    public ProductRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Product>> GetAllAsync() => await _context.Products.AsNoTracking().ToListAsync();
    public async Task<IReadOnlyList<Product>> GetFilteredAsync(int? categoryId, string sort)
    {
        var q = _context.Products.Where(x => !x.IsDeleted).Include(x => x.ProductCategories).ThenInclude(x => x.Category).Include(x => x.ProductBatches).AsQueryable();
        if (categoryId.HasValue) q = q.Where(x => x.ProductCategories.Any(pc => pc.CategoryId == categoryId.Value));
        if (sort == "cheap") q = q.OrderBy(x => x.ProductBatches.Where(b => b.IsActive).Select(b => (decimal?)b.Price).FirstOrDefault() ?? 0);
        else if (sort == "expensive") q = q.OrderByDescending(x => x.ProductBatches.Where(b => b.IsActive).Select(b => (decimal?)b.Price).FirstOrDefault() ?? 0);
        return await q.ToListAsync();
    }
    public async Task<IReadOnlyList<Product>> GetByCategoryAsync(int id) => await _context.Products.Where(x => !x.IsDeleted && x.ProductCategories.Any(pc => pc.CategoryId == id)).Include(x => x.ProductCategories).ThenInclude(x => x.Category).Include(x => x.ProductBatches).ToListAsync();
    public Task<Product?> GetByIdAsync(int id) => _context.Products.Include(x => x.ProductBatches).FirstOrDefaultAsync(x => x.Id == id);
    public async Task<IReadOnlyList<ProductImage>> GetImagesAsync(int id) => await _context.Set<ProductImage>().AsNoTracking().Where(x => x.ProductId == id).ToListAsync();
    public Task<ProductImage?> GetImageByIdAsync(int id) => _context.Set<ProductImage>().FirstOrDefaultAsync(x => x.Id == id);
    public async Task<bool> DeleteImageAsync(int id) { var image = await _context.Set<ProductImage>().FindAsync(id); if (image is null) return false; _context.Remove(image); return await _context.SaveChangesAsync() > 0; }
    public async Task<Product> InsertAsync(Product product) { _context.Products.Add(product); await _context.SaveChangesAsync(); return product; }
    public async Task<Product> UpdateAsync(Product product) { _context.Products.Update(product); await _context.SaveChangesAsync(); return product; }
    public async Task<ProductImage> InsertImageAsync(ProductImage image) { _context.Set<ProductImage>().Add(image); await _context.SaveChangesAsync(); return image; }
    public Task<ProductBatch?> GetBatchByIdAsync(int id) => _context.ProductBatches.FirstOrDefaultAsync(x => x.Id == id);
    public Task<ProductBatch?> GetActiveBatchAsync(int productId) => _context.ProductBatches.Where(x => x.ProductID == productId && x.IsActive).OrderBy(x => x.CreateDate).FirstOrDefaultAsync();
    public async Task<IReadOnlyList<ProductBatch>> GetBatchesAsync(int productId) => await _context.ProductBatches.Where(x => x.ProductID == productId).Include(x => x.Product).OrderBy(x => x.CreateDate).ToListAsync();
    public async Task<ProductBatch> InsertBatchAsync(ProductBatch batch) { _context.ProductBatches.Add(batch); await _context.SaveChangesAsync(); return batch; }
    public async Task<ProductBatch?> UpdateBatchAsync(ProductBatch batch) { var existing = await _context.ProductBatches.FindAsync(batch.Id); if (existing is null) return null; _context.Entry(existing).CurrentValues.SetValues(batch); await _context.SaveChangesAsync(); return existing; }
}
