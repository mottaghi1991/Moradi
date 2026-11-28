using Domain.Main;

namespace Application.MainPage;

public sealed class GetSiteSettingsUseCase : IGetSiteSettingsUseCase
{
    private readonly ISiteSettingsRepository _repository;

    public GetSiteSettingsUseCase(ISiteSettingsRepository repository)
    {
        _repository = repository;
    }

    public Task<Setting> ExecuteAsync() => _repository.GetAsync();
}
