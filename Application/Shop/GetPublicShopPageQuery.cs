namespace Application.Shop;

public sealed class GetPublicShopPageQuery : IGetPublicShopPageQuery
{
    private readonly ICategory _categories;
    private readonly IProduct _products;

    public GetPublicShopPageQuery(ICategory categories, IProduct products)
    {
        _categories = categories;
        _products = products;
    }

    public async Task<PublicShopPageData> ExecuteAsync(int? categoryId, string? sort) => new(
        await _categories.GetAllByActive(true),
        await _products.getByFilter(categoryId, sort));
}
