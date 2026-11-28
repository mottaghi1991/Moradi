using Domain.Main;

namespace Application.MainPage;

public sealed class PopUpService : IPopUpService
{
    private readonly IPopUpRepository _repository;

    public PopUpService(IPopUpRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<PopUp>> GetAllAsync() => _repository.GetAllAsync();

    public Task<IReadOnlyList<PopUp>> GetByStatusAsync(bool isActive) =>
        _repository.GetByStatusAsync(isActive);

    public Task<PopUp?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public Task<bool> InsertAsync(PopUp popUp) => _repository.InsertAsync(popUp);

    public Task<bool> UpdateAsync(PopUp popUp) => _repository.UpdateAsync(popUp);

    public Task<bool> DeleteAsync(PopUp popUp) => _repository.DeleteAsync(popUp);
}
