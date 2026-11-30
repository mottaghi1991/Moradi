using Domain.Shop;

namespace Application.Shop;

public interface IGetPublicShopPageUseCase
{
    Task<PublicShopPageData> ExecuteAsync(int? categoryId, string? sort);
}

public sealed record PublicShopPageData(IEnumerable<Category> Categories, IEnumerable<Product> Products);
