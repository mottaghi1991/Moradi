using Application.Legacy.Dto.Shop.CartDto;
using Domain.Shop;

namespace Application.Shop;

public sealed class CartService : ICartService
{
    private readonly ICartRepository _repository;
    private readonly ICartItemService _cartItems;
    private readonly IProductService _products;
    private readonly IProvinceService _province;
    public CartService(ICartRepository repository, ICartItemService cartItems, IProductService products, IProvinceService province)
    { _repository = repository; _cartItems = cartItems; _products = products; _province = province; }
    public Task<bool> AddToDbCart(int userId, int productId, int quantity, int batchId, decimal unitPrice) =>
        _repository.AddProductAsync(userId, productId, quantity, batchId, unitPrice);
    public Task<Cart?> GetCartByUserId(int UserId) => _repository.GetByUserAsync(UserId);
    public Task<CartItem?> GetCartItemAsync(int UserId, int productId) => _repository.GetItemAsync(UserId, productId);
    public Task<bool> Insert(Cart cart) => _repository.InsertAsync(cart);
    public Task<bool> RemoveUserCart(int UserId) => _repository.DeleteForUserAsync(UserId);
    public Task<bool> Update(Cart cart) => _repository.UpdateAsync(cart);
    public async Task<IEnumerable<CartItemDto>> UpdateCart(int UserId) => await _repository.GetItemsAsync(UserId);
    public async Task UpdateCartItemAsync(int userId, int productId, int quantity) => await _repository.SetItemQuantityAsync(userId, productId, quantity);

    public async Task<CartAddResult> AddCartItemAsync(int userId, int productId, int quantity)
    {
        var product = await _products.GetShowProductDetailVmByProductId(productId);
        if (product is null) return new(CartAddOutcome.InvalidProduct, 0, Array.Empty<CartItemDto>());
        if (product.Stock <= 0) return new(CartAddOutcome.OutOfStock, product.Stock, Array.Empty<CartItemDto>());
        if (quantity > product.Stock) return new(CartAddOutcome.QuantityExceedsStock, product.Stock, Array.Empty<CartItemDto>());
        var batch = await _products.GetActiveBatchForProduct(productId);
        if (batch is null || !await AddToDbCart(userId, productId, quantity, batch.Id, batch.Price))
            return new(CartAddOutcome.Failed, product.Stock, Array.Empty<CartItemDto>());
        return new(CartAddOutcome.Added, product.Stock, (await UpdateCart(userId)).ToList());
    }

    public async Task MergeGuestCartAsync(int userId, IEnumerable<CartItemDto> guestCart)
    {
        foreach (var item in guestCart)
        {
            var batch = await _products.GetActiveBatchForProduct(item.ProductId);
            if (batch is null) continue;
            var usage = await _products.GetBatchUsageAsync(batch.Id);
            if (usage is null || usage.RemainingCount <= 0) continue;
            var existing = await GetCartItemAsync(userId, item.ProductId);
            var total = Math.Min((existing?.Quantity ?? 0) + item.Quantity, usage.RemainingCount);
            if (total <= 0) continue;
            if (existing is not null) await UpdateCartItemAsync(userId, item.ProductId, total);
            else await AddToDbCart(userId, item.ProductId, total, batch.Id, batch.Price);
        }
    }

    public async Task<CartQuantityOutcome> UpdateQuantityAsync(int userId, int productId, int quantity)
    {
        var cart = await GetCartByUserId(userId);
        if (cart is null) return CartQuantityOutcome.CartNotFound;
        var item = cart.Items.FirstOrDefault(entry => entry.ProductId == productId);
        if (item is null) return CartQuantityOutcome.ItemNotFound;
        var batch = await _products.GetActiveBatchForProduct(productId);
        if (batch is null) return CartQuantityOutcome.NoActiveBatch;
        var usage = await _products.GetBatchUsageAsync(batch.Id);
        var remaining = usage?.RemainingCount ?? 0;
        if (remaining <= 0) return CartQuantityOutcome.OutOfStock;
        if (quantity > remaining) return CartQuantityOutcome.QuantityExceedsStock;
        item.Quantity = quantity;
        item.ProductBatchId = batch.Id;
        await _cartItems.UpdateAsync(item);
        return CartQuantityOutcome.Updated;
    }

    public async Task<IReadOnlyList<CartDisplayItem>> GetDisplayItemsAsync(int userId, bool useActiveBatchPrice)
    {
        var items = await _cartItems.GetCartItemsAsync(userId);
        return items.Select(item => new CartDisplayItem(item.ProductId, item.Product.ProductName,
            useActiveBatchPrice ? (item.Product.ProductBatches.FirstOrDefault(batch => batch.IsActive)?.Price ?? 0) / 10 : item.UnitPrice,
            item.Quantity)).ToList();
    }

    public async Task<int> CalculateDeliveryPriceAsync(int userId, int provinceId)
    {
        var cart = await GetCartByUserId(userId);
        return cart is null ? 0 : await _province.CalculateShippingPriceAsync(provinceId, cart.Items.Sum(item => item.Product.Weight));
    }
}

public sealed record CartDisplayItem(int ProductId, string ProductName, decimal Price, int Quantity);
public sealed record CartAddResult(CartAddOutcome Outcome, int Stock, IReadOnlyList<CartItemDto> Cart);
public enum CartAddOutcome { InvalidProduct, OutOfStock, QuantityExceedsStock, Failed, Added }
public enum CartQuantityOutcome { CartNotFound, ItemNotFound, NoActiveBatch, OutOfStock, QuantityExceedsStock, Updated }
