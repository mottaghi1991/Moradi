using Domain.Shop;

namespace Application.Shop;

public interface ICreateShopOrderUseCase
{
    Task<ShopOrderCreationResult> Execute(int userId, int addressId, int sendPrice, string? discountCode);
}

public sealed record ShopOrderCreationResult(Order? Order, bool InvalidAddressOrPrice);
