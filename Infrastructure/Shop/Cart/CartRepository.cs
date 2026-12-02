using Application.Shop;
using Application.Legacy.Dto.Shop.CartDto;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class CartRepository : ICartRepository
{
    private readonly MyContext _context;
    public CartRepository(MyContext context) => _context = context;
    public async Task<bool> AddProductAsync(int userId, int productId, int quantity, int batchId, decimal unitPrice)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var cart = await _context.Carts.Include(x => x.Items).FirstOrDefaultAsync(x => x.UserId == userId);
            if (cart is null)
            {
                cart = new Cart { UserId = userId, Items = new List<CartItem>() };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }
            var item = cart.Items.FirstOrDefault(x => x.ProductId == productId);
            if (item is null) _context.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = productId, Quantity = quantity, UnitPrice = unitPrice, ProductBatchId = batchId });
            else item.Quantity += quantity;
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch { await tx.RollbackAsync(); return false; }
    }
    public Task<Cart?> GetByUserAsync(int userId) => _context.Carts.Include(x => x.Items).ThenInclude(x => x.Product).ThenInclude(x => x.ProductBatches).FirstOrDefaultAsync(x => x.UserId == userId);
    public Task<CartItem?> GetItemAsync(int userId, int productId) => _context.Carts.Where(x => x.UserId == userId).SelectMany(x => x.Items).Include(x => x.Product).FirstOrDefaultAsync(x => x.ProductId == productId);
    public async Task<bool> InsertAsync(Cart cart) { _context.Carts.Add(cart); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> UpdateAsync(Cart cart) { _context.Carts.Update(cart); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> DeleteForUserAsync(int userId)
    {
        var cart = await _context.Carts.FirstOrDefaultAsync(x => x.UserId == userId);
        if (cart is null) return false;
        _context.Carts.Remove(cart);
        return await _context.SaveChangesAsync() > 0;
    }
    public async Task<IReadOnlyList<CartItemDto>> GetItemsAsync(int userId) => await _context.Carts.AsNoTracking().Where(x => x.UserId == userId)
        .SelectMany(x => x.Items).Select(x => new CartItemDto { ProductId = x.ProductId, Quantity = x.Quantity, Price = x.UnitPrice, ProductName = x.Product.ProductName }).ToListAsync();
    public async Task<bool> SetItemQuantityAsync(int userId, int productId, int quantity)
    {
        var item = await _context.Carts.Where(x => x.UserId == userId).SelectMany(x => x.Items).FirstOrDefaultAsync(x => x.ProductId == productId);
        if (item is null) return false;
        item.Quantity = quantity;
        return await _context.SaveChangesAsync() > 0;
    }
}
