using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class DiscountRepository : IDiscountRepository
{
    private readonly MyContext _context;
    public DiscountRepository(MyContext context) => _context = context;
    public Task<Discount?> GetByIdAsync(int id) => _context.Discounts.FirstOrDefaultAsync(x => x.Id == id);
    public Task<Discount?> GetAvailableByCodeAsync(string code) => _context.Discounts.AsNoTracking()
        .FirstOrDefaultAsync(x => x.Code == code && !x.IsDeleted && !x.IsUsed && x.OrderId == null);
    public async Task<IReadOnlyList<Discount>> GetByStatusAsync(bool? status)
    {
        var query = _context.Discounts.AsNoTracking().AsQueryable();
        if (status.HasValue) query = query.Where(x => x.IsUsed == status.Value);
        return await query.ToListAsync();
    }
    public Task<Discount?> GetByOrderIdAsync(int orderId) => _context.Discounts.FirstOrDefaultAsync(x => x.OrderId == orderId);
    public async Task<Discount> InsertAsync(Discount discount) { _context.Discounts.Add(discount); await _context.SaveChangesAsync(); return discount; }
    public async Task<Discount?> UpdateAsync(Discount discount)
    {
        var current = await _context.Discounts.FindAsync(discount.Id);
        if (current is null) return null;
        _context.Entry(current).CurrentValues.SetValues(discount);
        await _context.SaveChangesAsync();
        return current;
    }
}
