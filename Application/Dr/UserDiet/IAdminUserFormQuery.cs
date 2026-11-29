using Application.Legacy.Dto.ViewModel.Dr;
using Domain.Dr;

namespace Application.Dr;

public interface IAdminUserFormQuery
{
    Task<ShowUserFormVM> BuildAsync(UserDiet order);
}
