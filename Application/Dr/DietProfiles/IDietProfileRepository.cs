using Domain;
using Domain.User;

namespace Application.Dr;

public interface IDietProfileRepository
{
    Task<IReadOnlyList<DietProfile>> GetProfilesAsync(int ownerUserId);
    Task<DietProfile?> GetProfileAsync(int ownerUserId, int profileId);
    Task<DietProfile> EnsureSelfProfileAsync(MyUser owner, string relationship);
    Task<bool> OwnerExistsAsync(int ownerUserId);
    Task<DietProfile?> CreateAsync(int ownerUserId, string fullName, string relationship, Gender gender, DateTime? birthDate);
}
