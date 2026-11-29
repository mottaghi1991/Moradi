using Domain.Shop;

namespace Application.Shop;

public sealed class CategoryService : ICategory
{
    private readonly ICategoryRepository _repository;
    public CategoryService(ICategoryRepository repository) => _repository = repository;
    public async Task<IEnumerable<Category>> GetAllByActive(bool active) => await _repository.GetAllAsync(active);
    public async Task<IEnumerable<Category>> GetAllCategory() => await _repository.GetAllAsync();
    public Task<Category> Insert(Category Category) => _repository.InsertAsync(Category);
    public Task<Category> Update(Category Category) => _repository.UpdateAsync(Category);
    public Task<bool> Delete(int CategoryId) => _repository.SoftDeleteAsync(CategoryId, DateTime.Now);
    public Task<Category?> GetCategoryById(int CategoryId) => _repository.GetByIdAsync(CategoryId);
    public async Task<IEnumerable<ProductCategory>> GetCateoryOfProduct(int ProductId) => await _repository.GetProductCategoriesAsync(ProductId);
    public Task<bool> BulkDeletePC(List<ProductCategory> productCategories) => _repository.DeleteProductCategoriesAsync(productCategories);
    public Task<bool> BulkInsertPC(List<ProductCategory> productCategories) => _repository.InsertProductCategoriesAsync(productCategories);
    public Task<bool> ReplaceProductCategoriesAsync(int productId, IEnumerable<int> categoryIds)
    {
        var replacement = categoryIds.Distinct().Select(categoryId => new ProductCategory
        {
            ProductId = productId,
            CategoryId = categoryId
        }).ToArray();
        return _repository.ReplaceProductCategoriesAsync(productId, replacement);
    }
}
