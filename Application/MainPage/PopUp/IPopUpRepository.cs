using Domain.Main;

namespace Application.MainPage;

public interface IPopUpRepository
{
    Task<IReadOnlyList<PopUp>> GetAllAsync();
    Task<IReadOnlyList<PopUp>> GetByStatusAsync(bool isActive);
    Task<PopUp?> GetByIdAsync(int id);
    Task<bool> InsertAsync(PopUp popUp);
    Task<bool> UpdateAsync(PopUp popUp);
    Task<bool> DeleteAsync(PopUp popUp);
}
