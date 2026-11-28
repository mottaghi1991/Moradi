using Domain.Shop;

namespace Application.Shop;

public interface ICartItemRepository
{
    Task<IReadOnlyList<CartItem>> GetForUserAsync(int userId);
    Task<CartItem?> GetForUserAndProductAsync(int userId, int productId);
    Task<bool> InsertAsync(CartItem item);
    Task<bool> UpdateAsync(CartItem item);
    Task<bool> DeleteAsync(CartItem item);
}
