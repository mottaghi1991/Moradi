using Domain.Dr;

namespace Application.MainPage;

public sealed class SliderService : ISliderService
{
    private readonly ISliderRepository _repository;

    public SliderService(ISliderRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<Slider>> GetAllAsync() => _repository.GetAllAsync();

    public Task<Slider?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public Task<bool> UpdateAsync(Slider slider) => _repository.UpdateAsync(slider);
}
