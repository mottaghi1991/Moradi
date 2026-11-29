using Application.Legacy.Dto.Shop.CartDto;

namespace Application.Shop;

public enum CartAddOutcome { InvalidProduct, OutOfStock, QuantityExceedsStock, Failed, Added }
public enum CartQuantityOutcome { CartNotFound, ItemNotFound, NoActiveBatch, OutOfStock, QuantityExceedsStock, Updated }

public sealed record CartDisplayItem(int ProductId, string ProductName, decimal Price, int Quantity);
public sealed record CartAddResult(CartAddOutcome Outcome, int Stock, IReadOnlyList<CartItemDto> Cart);

public interface ICartUseCase
{
    Task<CartAddResult> AddAsync(int userId, int productId, int quantity);
    Task MergeGuestCartAsync(int userId, IEnumerable<CartItemDto> guestCart);
    Task<CartQuantityOutcome> UpdateQuantityAsync(int userId, int productId, int quantity);
    Task<bool> RemoveAsync(int userId, int productId);
    Task<IReadOnlyList<CartDisplayItem>> GetDisplayItemsAsync(int userId, bool useActiveBatchPrice);
}
