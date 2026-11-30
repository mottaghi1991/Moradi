using Application.Legacy.Dto.ViewModel.Dr.DietVm;

namespace Application.MainPage;

public interface IGetDietDetailPageUseCase
{
    Task<ShowDietDetailVm?> ExecuteAsync(int dietId);
}
