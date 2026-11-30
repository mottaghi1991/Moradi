using Domain.Main;

namespace Application.MainPage;

public sealed class SiteSettingsService : ISiteSettingsService
{
    private readonly ISiteSettingsRepository _repository;

    public SiteSettingsService(ISiteSettingsRepository repository) => _repository = repository;

    public Task<Setting> GetAsync() => _repository.GetAsync();
    public Task<bool> UpdateAsync(Setting setting) => _repository.UpdateAsync(setting);
}
