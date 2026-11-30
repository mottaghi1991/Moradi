using Domain.Main;

namespace Application.MainPage;

public interface ISiteSettingsService
{
    Task<Setting> GetAsync();
    Task<bool> UpdateAsync(Setting setting);
}
