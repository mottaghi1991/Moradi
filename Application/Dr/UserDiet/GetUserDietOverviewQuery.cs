using Application.Users;

namespace Application.Dr;

public sealed class GetUserDietOverviewQuery : IGetUserDietOverviewQuery
{
    private readonly IUser _users;
    private readonly IDietProfileService _profiles;
    private readonly IUserDiet _userDiets;

    public GetUserDietOverviewQuery(IUser users, IDietProfileService profiles, IUserDiet userDiets)
    {
        _users = users;
        _profiles = profiles;
        _userDiets = userDiets;
    }

    public async Task<UserDietOverviewData?> Execute(int userId, int? activeProfileId)
    {
        var owner = await _users.GetUserByUserId(userId);
        if (owner == null)
            return null;

        var selfProfile = await _profiles.EnsureSelfProfileAsync(owner);
        var profiles = await _profiles.GetProfilesAsync(userId);
        var activeProfile = activeProfileId.HasValue
            ? await _profiles.GetProfileAsync(userId, activeProfileId.Value)
            : null;
        activeProfile ??= selfProfile;

        var legacyDiets = await _userDiets.GetLegacyDietsByUserId(userId);
        var diets = await _userDiets.GetAllDietsByProfileId(userId, activeProfile.Id);

        return new(profiles, activeProfile, legacyDiets, diets);
    }
}
