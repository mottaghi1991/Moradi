using Application.Users;
using Domain.User;

namespace Application.Dr;

public sealed class DietProfileUseCase
{
    private readonly IUserService _users;
    private readonly IDietProfileService _profiles;

    public DietProfileUseCase(IUserService users, IDietProfileService profiles)
    {
        _users = users;
        _profiles = profiles;
    }

    public async Task<DietProfilePageData?> GetPageAsync(int ownerUserId)
    {
        var owner = await _users.GetUserByUserId(ownerUserId);
        if (owner == null)
            return null;

        var selfProfile = await _profiles.EnsureSelfProfileAsync(owner);
        var profiles = await _profiles.GetProfilesAsync(ownerUserId);
        return new(selfProfile, profiles);
    }

    public async Task<IReadOnlyList<DietProfile>?> GetManagementPageAsync(int ownerUserId)
    {
        if (await _users.GetUserByUserId(ownerUserId) == null)
            return null;

        return await _profiles.GetProfilesAsync(ownerUserId);
    }
}

public sealed record DietProfilePageData(
    DietProfile SelfProfile,
    IReadOnlyList<DietProfile> Profiles);
