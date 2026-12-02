using Application.Shop;
using Infrastructure.Persistence;
using Domain;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class OrderItemRepository : IOrderItemRepository
{
    private readonly MyContext _context;
    public OrderItemRepository(MyContext context) => _context = context;
    public async Task<int> GetCommittedQuantityByBatchAsync(int batchId) => await _context.Set<OrderItem>().Include(x => x.Order)
        .Where(x => x.ProductBatchId == batchId && x.Order.Status != OrderStatus.Pending).SumAsync(x => (int?)x.Quantity) ?? 0;
    public async Task<IReadOnlyList<OrderItem>> GetByBatchAsync(int batchId) => await _context.Set<OrderItem>().AsNoTracking().Where(x => x.ProductBatchId == batchId).ToListAsync();
    public async Task<IReadOnlyList<OrderItem>> GetCommittedByBatchAsync(int batchId) => await _context.Set<OrderItem>().AsNoTracking().Include(x => x.Order)
        .Where(x => x.ProductBatchId == batchId && x.Order.Status != OrderStatus.Pending).ToListAsync();
}
