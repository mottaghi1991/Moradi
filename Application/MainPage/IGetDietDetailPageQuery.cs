using Application.Legacy.Dto.ViewModel.Dr.DietVm;

namespace Application.MainPage;

public interface IGetDietDetailPageQuery
{
    Task<ShowDietDetailVm?> ExecuteAsync(int dietId);
}
