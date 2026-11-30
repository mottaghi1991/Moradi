using Domain;
using Domain.Dr;
using Domain.User;

namespace Application.Dr;

public sealed class DietProfileService : IDietProfileService
{
    private const string SelfRelationship = "خودم";
    private readonly IDietProfileRepository _repository;

    public DietProfileService(IDietProfileRepository repository) => _repository = repository;

    public Task<IReadOnlyList<DietProfile>> GetProfilesAsync(int ownerUserId) =>
        _repository.GetProfilesAsync(ownerUserId);

    public Task<DietProfile?> GetProfileAsync(int ownerUserId, int profileId) =>
        _repository.GetProfileAsync(ownerUserId, profileId);

    public Task<DietProfile> EnsureSelfProfileAsync(MyUser owner) =>
        _repository.EnsureSelfProfileAsync(owner, SelfRelationship);

    public async Task<DietProfile?> CreateAsync(int ownerUserId, string fullName, string relationship, Gender gender, DateTime? birthDate)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(relationship)
            || fullName.Trim().Length > 200 || relationship.Trim().Length > 100 || !Enum.IsDefined(gender))
            return null;

        return await _repository.CreateAsync(ownerUserId, fullName.Trim(), relationship.Trim(), gender, birthDate);
    }
}
