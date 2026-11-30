using Domain.Seo;

namespace Application.Seo;

public sealed class SeoSettingService : ISeoSettingService
{
    private readonly ISeoSettingRepository _repository;

    public SeoSettingService(ISeoSettingRepository repository)
    {
        _repository = repository;
    }

    public Task<SeoData?> GetPublicData() => _repository.GetPublicDataAsync();

    public Task<SeoData?> GetSeoDataByURL(string url) => _repository.GetByUrlAsync(url);

    public async Task<bool> update(SeoData seoData) =>
        await _repository.UpdateAsync(seoData) is not null;

    public async Task<bool> Insert(SeoData seoData) =>
        await _repository.InsertAsync(seoData) is not null;
}
