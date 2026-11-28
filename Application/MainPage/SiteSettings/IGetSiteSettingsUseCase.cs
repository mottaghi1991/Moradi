using Domain.Main;

namespace Application.MainPage;

public interface IGetSiteSettingsUseCase
{
    Task<Setting> ExecuteAsync();
}
