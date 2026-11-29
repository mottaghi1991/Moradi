using Application.Users;
using Domain.User;

namespace Application.Dr;

public sealed class GetDietProfileManagementPageQuery : IGetDietProfileManagementPageQuery
{
    private readonly IUser _users;
    private readonly IDietProfileService _profiles;

    public GetDietProfileManagementPageQuery(IUser users, IDietProfileService profiles)
    {
        _users = users;
        _profiles = profiles;
    }

    public async Task<IReadOnlyList<DietProfile>?> ExecuteAsync(int ownerUserId)
    {
        if (await _users.GetUserByUserId(ownerUserId) == null)
            return null;
        return await _profiles.GetProfilesAsync(ownerUserId);
    }
}
