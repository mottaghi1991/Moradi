using Application.Shop;
using Infrastructure.Persistence;
using Domain.Shop;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Shop;

public sealed class ProvinceRepository : IProvinceRepository
{
    private readonly MyContext _context;

    public ProvinceRepository(MyContext context) => _context = context;

    public async Task<IReadOnlyList<Province>> GetAllAsync() => await _context.Provinces.AsNoTracking().ToListAsync();
    public async Task<IReadOnlyList<City>> GetCitiesAsync(int provinceId) => await _context.Cities.AsNoTracking().Where(x => x.ProvinceId == provinceId).ToListAsync();

    public async Task<IReadOnlyList<PostPrice>> GetPricesAsync(int? provinceId = null)
    {
        var query = _context.PostPrices.AsNoTracking().Include(x => x.province).AsQueryable();
        if (provinceId.HasValue) query = query.Where(x => x.ProvicesId == provinceId.Value);
        return await query.ToListAsync();
    }

    public Task<PostPrice?> GetPriceByIdAsync(int id) => _context.PostPrices.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<bool> InsertPriceAsync(PostPrice price)
    {
        _context.PostPrices.Add(price);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> UpdatePriceAsync(PostPrice price)
    {
        var existing = await _context.PostPrices.FindAsync(price.Id);
        if (existing is null) return false;
        _context.Entry(existing).CurrentValues.SetValues(price);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeletePriceAsync(PostPrice price)
    {
        var existing = await _context.PostPrices.FindAsync(price.Id);
        if (existing is null) return false;
        _context.PostPrices.Remove(existing);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<IReadOnlyList<PostPrice>> GetActivePricesByProvinceAsync(int provinceId) =>
        await _context.PostPrices.AsNoTracking().Where(x => x.ProvicesId == provinceId && !x.IsDeleted).OrderBy(x => x.Weight).ToListAsync();
}
