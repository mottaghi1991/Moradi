using Application.Legacy.Dto.Shop.CartDto;
using Domain.Shop;

namespace Application.Shop;

public interface ICartRepository
{
    Task<bool> AddProductAsync(int userId, int productId, int quantity, int batchId, decimal unitPrice);
    Task<Cart?> GetByUserAsync(int userId);
    Task<CartItem?> GetItemAsync(int userId, int productId);
    Task<bool> InsertAsync(Cart cart);
    Task<bool> UpdateAsync(Cart cart);
    Task<bool> DeleteForUserAsync(int userId);
    Task<IReadOnlyList<CartItemDto>> GetItemsAsync(int userId);
    Task<bool> SetItemQuantityAsync(int userId, int productId, int quantity);
}
