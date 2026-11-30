using Domain.Shop;

namespace Application.Shop;

public interface IReplaceProductCategoriesUseCase
{
    Task<bool> ExecuteAsync(int productId, IEnumerable<int> categoryIds);
}

public sealed class ReplaceProductCategoriesUseCase : IReplaceProductCategoriesUseCase
{
    private readonly ICategoryService _categories;

    public ReplaceProductCategoriesUseCase(ICategoryService categories) => _categories = categories;

    public Task<bool> ExecuteAsync(int productId, IEnumerable<int> categoryIds)
    {
        var replacement = categoryIds.Distinct().Select(categoryId => new ProductCategory
        {
            ProductId = productId,
            CategoryId = categoryId
        }).ToArray();
        return _categories.ReplaceProductCategoriesAsync(productId, replacement);
    }
}
