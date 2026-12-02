using Application.Seo;
using Infrastructure.Persistence;
using Domain.Seo;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Seo;

public sealed class SeoSettingRepository : ISeoSettingRepository
{
    private readonly MyContext _context;

    public SeoSettingRepository(MyContext context)
    {
        _context = context;
    }

    public async Task<SeoData?> GetPublicDataAsync() =>
        await _context.Set<SeoData>().AsNoTracking().FirstOrDefaultAsync();

    public async Task<SeoData?> GetByUrlAsync(string url) =>
        await _context.Set<SeoData>().AsNoTracking().FirstOrDefaultAsync(item => item.EntityType == url);

    public async Task<SeoData?> InsertAsync(SeoData seoData)
    {
        _context.Set<SeoData>().Add(seoData);
        await _context.SaveChangesAsync();
        return seoData;
    }

    public async Task<SeoData?> UpdateAsync(SeoData seoData)
    {
        var existing = await _context.Set<SeoData>().FindAsync(seoData.Id);
        if (existing is null) return null;
        _context.Entry(existing).CurrentValues.SetValues(seoData);
        await _context.SaveChangesAsync();
        return existing;
    }
}
