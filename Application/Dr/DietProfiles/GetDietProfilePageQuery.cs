using Application.Users;

namespace Application.Dr;

public sealed class GetDietProfilePageQuery : IGetDietProfilePageQuery
{
    private readonly IUser _users;
    private readonly IDietProfileService _profiles;

    public GetDietProfilePageQuery(IUser users, IDietProfileService profiles)
    {
        _users = users;
        _profiles = profiles;
    }

    public async Task<DietProfilePageData?> Execute(int ownerUserId)
    {
        var owner = await _users.GetUserByUserId(ownerUserId);
        if (owner == null)
            return null;

        var selfProfile = await _profiles.EnsureSelfProfileAsync(owner);
        var profiles = await _profiles.GetProfilesAsync(ownerUserId);
        return new(selfProfile, profiles);
    }
}
