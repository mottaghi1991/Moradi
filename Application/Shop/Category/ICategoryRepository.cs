using Domain.Shop;

namespace Application.Shop;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(bool? active = null);
    Task<Category?> GetByIdAsync(int id);
    Task<Category> InsertAsync(Category category);
    Task<Category> UpdateAsync(Category category);
    Task<bool> SoftDeleteAsync(int id, DateTime deletedAt);
    Task<IReadOnlyList<ProductCategory>> GetProductCategoriesAsync(int productId);
    Task<bool> InsertProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items);
    Task<bool> DeleteProductCategoriesAsync(IReadOnlyCollection<ProductCategory> items);
    Task<bool> ReplaceProductCategoriesAsync(int productId, IReadOnlyCollection<ProductCategory> replacement);
}
