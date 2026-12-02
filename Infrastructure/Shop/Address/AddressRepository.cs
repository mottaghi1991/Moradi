using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class AddressRepository : IAddressRepository
{
    private readonly MyContext _context;
    public AddressRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<ShippingAddres>> GetForUserAsync(int userId, bool deliveryAddress) => await _context.ShippingAddres
        .AsNoTracking().Where(x => x.UserId == userId && (deliveryAddress ? x.Latitude != null : x.Latitude == null)).ToListAsync();
    public Task<ShippingAddres?> GetByIdAsync(int id) => _context.ShippingAddres.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    public async Task<bool> InsertAsync(ShippingAddres address) { _context.ShippingAddres.Add(address); return await _context.SaveChangesAsync() > 0; }
}
