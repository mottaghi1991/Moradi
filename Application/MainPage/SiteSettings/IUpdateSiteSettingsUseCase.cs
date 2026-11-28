using Domain.Main;

namespace Application.MainPage;

public interface IUpdateSiteSettingsUseCase
{
    Task<bool> ExecuteAsync(Setting setting);
}
