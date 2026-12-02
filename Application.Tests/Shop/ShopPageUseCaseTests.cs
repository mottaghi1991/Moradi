using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ShopPageUseCaseTests
{
    [Fact]
    public async Task GetPublicShopPage_RequestsActiveCategoriesAndFilteredProducts()
    {
        var categories = new[] { new Category { Id = 2 } };
        var products = new[] { new Product { ProductName = "Tea" } };
        var categoryService = new Mock<ICategoryService>();
        var productService = new Mock<IProductService>();
        categoryService.Setup(x => x.GetAllByActive(true)).ReturnsAsync(categories);
        productService.Setup(x => x.GetByFilterAsync(2, "price")).ReturnsAsync(products);
        var useCase = new GetPublicShopPageUseCase(categoryService.Object, productService.Object);

        var result = await useCase.ExecuteAsync(2, "price");

        Assert.Same(categories, result.Categories);
        Assert.Same(products, result.Products);
        categoryService.Verify(x => x.GetAllByActive(true), Times.Once);
        productService.Verify(x => x.GetByFilterAsync(2, "price"), Times.Once);
    }
}
