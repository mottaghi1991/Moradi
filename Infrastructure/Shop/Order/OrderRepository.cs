using Application.Shop;
using Infrastructure.Persistence;
using Domain;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class OrderRepository : IOrderRepository
{
    private readonly MyContext _context;
    public OrderRepository(MyContext context) => _context = context;
    private IQueryable<Order> FullQuery() => _context.Set<Order>().Include(x => x.User).Include(x => x.discounts).Include(x => x.ShippingAddress).ThenInclude(x => x.province).Include(x => x.OrderItems).ThenInclude(x => x.Product);
    public async Task<IReadOnlyList<Order>> GetAllAsync() => await FullQuery().OrderByDescending(x => x.PaymentDate).ToListAsync();
    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPageAsync(int? userId, string paymentStatus, string fullName, string mobile, int page, int size)
    {
        var q = FullQuery().AsQueryable();
        if (!string.IsNullOrWhiteSpace(paymentStatus) && int.TryParse(paymentStatus, out var status)) q = q.Where(x => x.Status == (OrderStatus)status);
        if (!string.IsNullOrWhiteSpace(fullName)) q = q.Where(x => x.User.FullName.Contains(fullName));
        if (!string.IsNullOrWhiteSpace(mobile)) q = q.Where(x => x.User.UserName.Contains(mobile));
        var totalCount = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.PaymentDate).Skip((page - 1) * size).Take(size).ToListAsync();
        return (items, totalCount);
    }
    public async Task<IReadOnlyList<Order>> GetByUserAsync(int id) => await FullQuery().Where(x => x.UserId == id).OrderByDescending(x => x.PaymentDate).ToListAsync();
    public Task<Order?> GetFirstByUserAsync(int id) => _context.Set<Order>().Include(x => x.OrderItems).ThenInclude(x => x.Product).FirstOrDefaultAsync(x => x.UserId == id);
    public Task<Order?> GetByAuthorityAsync(string authority) => _context.Set<Order>().Include(x => x.OrderItems).Include(x => x.ShippingAddress).Include(x => x.User).FirstOrDefaultAsync(x => x.PaymentAuthority == authority);
    public Task<Order?> GetByIdAsync(int id) => _context.Set<Order>().Include(x => x.ShippingAddress).Include(x => x.User).Include(x => x.OrderItems).ThenInclude(x => x.Product).FirstOrDefaultAsync(x => x.Id == id);
    public async Task<bool> InsertAsync(Order order) { _context.Set<Order>().Add(order); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> CompleteCheckoutAsync(Order order, int userId, IReadOnlyCollection<int> batchIdsToDeactivate)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.Set<Order>().Add(order);
            var cart = await _context.Carts.FirstOrDefaultAsync(x => x.UserId == userId);
            if (cart is null) return false;
            if (batchIdsToDeactivate.Count > 0)
            {
                var batches = await _context.ProductBatches.Where(x => batchIdsToDeactivate.Contains(x.Id)).ToListAsync();
                foreach (var batch in batches) batch.IsActive = false;
            }
            _context.Carts.Remove(cart);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch { await tx.RollbackAsync(); return false; }
    }
    public async Task<bool> UpdateAsync(Order order) { _context.Set<Order>().Update(order); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> UpdateAuthorityAsync(int id, string authority) { var order = await _context.Set<Order>().FindAsync(id); if (order is null) return false; order.PaymentAuthority = authority; return await _context.SaveChangesAsync() > 0; }

    public async Task<bool> TrySetPendingAuthorityAsync(int id, int userId, string? previousAuthority, string authority)
    {
        var affected = await _context.Set<Order>()
            .Where(order => order.Id == id && order.UserId == userId && order.Status == OrderStatus.Pending &&
                order.PaymentAuthority == previousAuthority)
            .ExecuteUpdateAsync(update => update.SetProperty(order => order.PaymentAuthority, authority));
        return affected == 1;
    }
    public async Task<bool> TryMarkPaidAsync(string authority, int amount, string referenceId, DateTime paidAt)
    {
        var affected = await _context.Set<Order>()
            .Where(order => order.PaymentAuthority == authority && order.TotalAmount == amount && order.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(update => update
                .SetProperty(order => order.PaymentRefId, referenceId)
                .SetProperty(order => order.PaymentDate, (DateTime?)paidAt)
                .SetProperty(order => order.Status, OrderStatus.Paid));
        return affected == 1;
    }
}
