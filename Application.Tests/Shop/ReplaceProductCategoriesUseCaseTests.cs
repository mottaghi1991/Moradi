using Application.Shop;
using Domain.Shop;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ReplaceProductCategoriesUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_RemovesDuplicateCategoryIdsAndKeepsProductId()
    {
        var categories = new RecordingCategoryService();
        var useCase = new ReplaceProductCategoriesUseCase(categories);

        await useCase.ExecuteAsync(42, [3, 7, 3]);

        Assert.Equal(42, categories.ProductId);
        var replacement = Assert.IsAssignableFrom<IReadOnlyCollection<ProductCategory>>(categories.Replacement);
        Assert.Equal(new[] { 3, 7 }, replacement.Select(item => item.CategoryId));
        Assert.All(replacement, item => Assert.Equal(42, item.ProductId));
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsResultFromCategoryService()
    {
        var categories = new RecordingCategoryService { Result = false };
        var useCase = new ReplaceProductCategoriesUseCase(categories);

        var result = await useCase.ExecuteAsync(42, [3]);

        Assert.False(result);
    }

    private sealed class RecordingCategoryService : ICategoryService
    {
        public int ProductId { get; private set; }
        public IReadOnlyCollection<ProductCategory>? Replacement { get; private set; }
        public bool Result { get; init; } = true;

        public Task<bool> ReplaceProductCategoriesAsync(int productId, IReadOnlyCollection<ProductCategory> replacement)
        {
            ProductId = productId;
            Replacement = replacement;
            return Task.FromResult(Result);
        }

        public Task<IEnumerable<Category>> GetAllByActive(bool active) => throw new NotImplementedException();
        public Task<IEnumerable<Category>> GetAllCategory() => throw new NotImplementedException();
        public Task<Category> Insert(Category category) => throw new NotImplementedException();
        public Task<Category> Update(Category category) => throw new NotImplementedException();
        public Task<bool> Delete(int categoryId) => throw new NotImplementedException();
        public Task<Category?> GetCategoryById(int categoryId) => throw new NotImplementedException();
        public Task<IEnumerable<ProductCategory>> GetCateoryOfProduct(int productId) => throw new NotImplementedException();
        public Task<bool> BulkDeletePC(List<ProductCategory> productCategories) => throw new NotImplementedException();
        public Task<bool> BulkInsertPC(List<ProductCategory> productCategories) => throw new NotImplementedException();
    }
}
