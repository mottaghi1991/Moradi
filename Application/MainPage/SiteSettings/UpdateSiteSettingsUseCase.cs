using Domain.Main;

namespace Application.MainPage;

public sealed class UpdateSiteSettingsUseCase : IUpdateSiteSettingsUseCase
{
    private readonly ISiteSettingsRepository _repository;

    public UpdateSiteSettingsUseCase(ISiteSettingsRepository repository)
    {
        _repository = repository;
    }

    public Task<bool> ExecuteAsync(Setting setting) => _repository.UpdateAsync(setting);
}
