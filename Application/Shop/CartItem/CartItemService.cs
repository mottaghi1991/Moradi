using Domain.Shop;

namespace Application.Shop;

public sealed class CartItemService : ICartItemService
{
    private readonly ICartItemRepository _repository;
    public CartItemService(ICartItemRepository repository) => _repository = repository;
    public async Task<List<CartItem>> GetCartItemsAsync(int userId) => (await _repository.GetForUserAsync(userId)).ToList();
    public Task<bool> InsertAsync(CartItem cartItem) => _repository.InsertAsync(cartItem);
    public Task<bool> UpdateAsync(CartItem cartItem) => _repository.UpdateAsync(cartItem);
    public async Task<bool> RemoveFromCartAsync(int userId, int productId)
    {
        var item = await _repository.GetForUserAndProductAsync(userId, productId);
        return item is not null && await _repository.DeleteAsync(item);
    }
}
