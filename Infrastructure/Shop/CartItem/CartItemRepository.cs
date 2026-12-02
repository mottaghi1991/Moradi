using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class CartItemRepository : ICartItemRepository
{
    private readonly MyContext _context;
    public CartItemRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<CartItem>> GetForUserAsync(int userId) => await _context.CartItems.AsNoTracking()
        .Include(x => x.Product).ThenInclude(x => x.ProductBatches).Where(x => x.Cart.UserId == userId).ToListAsync();
    public Task<CartItem?> GetForUserAndProductAsync(int userId, int productId) => _context.CartItems
        .Include(x => x.Cart).FirstOrDefaultAsync(x => x.Cart.UserId == userId && x.ProductId == productId);
    public async Task<bool> InsertAsync(CartItem item) { _context.CartItems.Add(item); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> UpdateAsync(CartItem item)
    {
        var current = await _context.CartItems.FindAsync(item.Id);
        if (current is null) return false;
        _context.Entry(current).CurrentValues.SetValues(item);
        return await _context.SaveChangesAsync() > 0;
    }
    public async Task<bool> DeleteAsync(CartItem item) { _context.CartItems.Remove(item); return await _context.SaveChangesAsync() > 0; }
}
