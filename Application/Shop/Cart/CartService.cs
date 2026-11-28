using Application.Legacy.Dto.Shop.CartDto;
using Application.Legacy.Extensions;
using Domain.Shop;
using System.Security.Claims;

namespace Application.Shop;

public sealed class CartService : ICart
{
    private readonly ICartRepository _repository;
    private readonly IProduct _product;
    private readonly IProvince _province;
    public CartService(ICartRepository repository, IProduct product, IProvince province)
    { _repository = repository; _product = product; _province = province; }
    public async Task<bool> AddToDbCart(ClaimsPrincipal user, int productId, int quantity)
    {
        var product = await _product.GetProductById(productId);
        var batch = product?.ProductBatches?.OrderBy(x => x.CreateDate).ThenBy(x => x.Id).FirstOrDefault(x => x.IsActive);
        return product is not null && batch is not null && await _repository.AddProductAsync(user.GetUserId(), productId, quantity, batch.Id, batch.Price);
    }
    public async Task<int> CalculatePrice(int UserId, int proviceId)
    {
        var cart = await _repository.GetByUserAsync(UserId);
        return cart is null ? 0 : await _province.PriceValue(proviceId, cart.Items.Sum(x => x.Product.Weight));
    }
    public Task<Cart?> GetCartByUserId(int UserId) => _repository.GetByUserAsync(UserId);
    public Task<CartItem?> GetCartItemAsync(int UserId, int productId) => _repository.GetItemAsync(UserId, productId);
    public Task<bool> Insert(Cart cart) => _repository.InsertAsync(cart);
    public Task<bool> RemoveUserCart(int UserId) => _repository.DeleteForUserAsync(UserId);
    public Task<bool> Update(Cart cart) => _repository.UpdateAsync(cart);
    public async Task<IEnumerable<CartItemDto>> UpdateCart(int UserId) => await _repository.GetItemsAsync(UserId);
    public async Task UpdateCartItemAsync(int userId, int productId, int quantity) => await _repository.SetItemQuantityAsync(userId, productId, quantity);
}
