namespace Application.Shop;

public sealed class GetPublicShopPageUseCase : IGetPublicShopPageUseCase
{
    private readonly ICategoryService _categories;
    private readonly IProductService _products;

    public GetPublicShopPageUseCase(ICategoryService categories, IProductService products)
    {
        _categories = categories;
        _products = products;
    }

    public async Task<PublicShopPageData> ExecuteAsync(int? categoryId, string? sort) => new(
        await _categories.GetAllByActive(true),
        await _products.GetByFilterAsync(categoryId, sort));
}
