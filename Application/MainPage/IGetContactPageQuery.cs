using Application.Legacy.Dto.ViewModel.main;

namespace Application.MainPage;

public interface IGetContactPageQuery
{
    Task<ShowContactUsVM> ExecuteAsync();
}
