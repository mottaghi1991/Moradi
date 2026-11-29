using Domain.User;

namespace Application.Dr;

public interface IGetDietProfilePageQuery
{
    Task<DietProfilePageData?> Execute(int ownerUserId);
}

public sealed record DietProfilePageData(
    DietProfile SelfProfile,
    IReadOnlyList<DietProfile> Profiles);
