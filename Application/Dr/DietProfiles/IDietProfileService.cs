using Domain.Dr;
using Domain;
using Domain.User;

namespace Application.Dr;

public static class DietProfileSession
{
    public const string ActiveProfileId = "ActiveDietProfileId";
}

public interface IDietProfileService
{
    Task<IReadOnlyList<DietProfile>> GetProfilesAsync(int ownerUserId);
    Task<DietProfile?> GetProfileAsync(int ownerUserId, int profileId);
    Task<DietProfile> EnsureSelfProfileAsync(MyUser owner);
    Task<DietProfile?> CreateAsync(int ownerUserId, string fullName, string relationship, Gender gender, DateTime? birthDate);
}
