using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Domain.Dr;

namespace Application.Dr;

public interface IGetUserDietOverviewQuery
{
    Task<UserDietOverviewData?> Execute(int userId, int? activeProfileId);
}

public sealed record UserDietOverviewData(
    IReadOnlyList<Domain.User.DietProfile> Profiles,
    Domain.User.DietProfile ActiveProfile,
    IEnumerable<ShowUserDietPanelVm> LegacyDiets,
    IEnumerable<ShowUserDietPanelVm> Diets);
