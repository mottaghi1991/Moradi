using Domain.Main;

namespace Application.MainPage;

public interface ISiteSettingsRepository
{
    Task<Setting> GetAsync();
    Task<bool> UpdateAsync(Setting setting);
}
