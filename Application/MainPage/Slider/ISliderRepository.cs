using Domain.Dr;

namespace Application.MainPage;

public interface ISliderRepository
{
    Task<IReadOnlyList<Slider>> GetAllAsync();
    Task<Slider?> GetByIdAsync(int id);
    Task<bool> UpdateAsync(Slider slider);
}
