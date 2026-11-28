using Domain.Seo;

namespace Application.Seo;

public interface ISeoSettingRepository
{
    Task<SeoData?> GetPublicDataAsync();
    Task<SeoData?> GetByUrlAsync(string url);
    Task<SeoData?> InsertAsync(SeoData seoData);
    Task<SeoData?> UpdateAsync(SeoData seoData);
}
