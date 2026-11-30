using Application.Legacy.Dto.ViewModel.main;

namespace Application.MainPage;

public interface IGetContactPageUseCase
{
    Task<ShowContactUsVM> ExecuteAsync();
}
