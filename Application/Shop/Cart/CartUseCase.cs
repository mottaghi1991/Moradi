using Application.Legacy.Dto.Shop.CartDto;

namespace Application.Shop;

public sealed class CartUseCase : ICartUseCase
{
    private readonly ICart _cart;
    private readonly ICartItem _cartItems;
    private readonly IProduct _products;

    public CartUseCase(ICart cart, ICartItem cartItems, IProduct products)
    {
        _cart = cart;
        _cartItems = cartItems;
        _products = products;
    }

    public async Task<CartAddResult> AddAsync(int userId, int productId, int quantity)
    {
        var product = await _products.GetShowProductDetailVmByProductId(productId);
        if (product == null) return new(CartAddOutcome.InvalidProduct, 0, Array.Empty<CartItemDto>());
        if (product.Stock <= 0) return new(CartAddOutcome.OutOfStock, product.Stock, Array.Empty<CartItemDto>());
        if (quantity > product.Stock) return new(CartAddOutcome.QuantityExceedsStock, product.Stock, Array.Empty<CartItemDto>());
        if (!await _cart.AddToDbCart(userId, productId, quantity))
            return new(CartAddOutcome.Failed, product.Stock, Array.Empty<CartItemDto>());
        var updated = await _cart.UpdateCart(userId);
        return new(CartAddOutcome.Added, product.Stock, updated.ToList());
    }

    public async Task MergeGuestCartAsync(int userId, IEnumerable<CartItemDto> guestCart)
    {
        foreach (var item in guestCart)
        {
            var batch = await _products.GetActiveBatchForProduct(item.ProductId);
            if (batch == null) continue;
            var usage = await _products.GetBatchUsageAsync(batch.Id);
            if (usage == null || usage.RemainingCount <= 0) continue;
            var existing = await _cart.GetCartItemAsync(userId, item.ProductId);
            var total = Math.Min((existing?.Quantity ?? 0) + item.Quantity, usage.RemainingCount);
            if (total <= 0) continue;
            if (existing != null) await _cart.UpdateCartItemAsync(userId, item.ProductId, total);
            else await _cart.AddToDbCart(userId, item.ProductId, total);
        }
    }

    public async Task<CartQuantityOutcome> UpdateQuantityAsync(int userId, int productId, int quantity)
    {
        var cart = await _cart.GetCartByUserId(userId);
        if (cart == null) return CartQuantityOutcome.CartNotFound;
        var item = cart.Items.FirstOrDefault(entry => entry.ProductId == productId);
        if (item == null) return CartQuantityOutcome.ItemNotFound;
        var batch = await _products.GetActiveBatchForProduct(productId);
        if (batch == null) return CartQuantityOutcome.NoActiveBatch;
        var usage = await _products.GetBatchUsageAsync(batch.Id);
        var remaining = usage?.RemainingCount ?? 0;
        if (remaining <= 0) return CartQuantityOutcome.OutOfStock;
        if (quantity > remaining) return CartQuantityOutcome.QuantityExceedsStock;
        item.Quantity = quantity;
        item.ProductBatchId = batch.Id;
        await _cartItems.UpdateAsync(item);
        return CartQuantityOutcome.Updated;
    }

    public Task<bool> RemoveAsync(int userId, int productId) => _cartItems.RemoveFromCartAsync(userId, productId);

    public async Task<IReadOnlyList<CartDisplayItem>> GetDisplayItemsAsync(int userId, bool useActiveBatchPrice)
    {
        var items = await _cartItems.GetCartItemsAsync(userId);
        return items.Select(item => new CartDisplayItem(
            item.ProductId,
            item.Product.ProductName,
            useActiveBatchPrice
                ? (item.Product.ProductBatches.FirstOrDefault(batch => batch.IsActive)?.Price ?? 0) / 10
                : item.UnitPrice,
            item.Quantity)).ToList();
    }
}
