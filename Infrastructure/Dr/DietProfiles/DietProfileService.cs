using Application.Dr;
using Data;
using Domain;
using Domain.Dr;
using Domain.User;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr.DietProfiles;

public sealed class DietProfileService : IDietProfileService
{
    private const string SelfRelationship = "خودم";
    private readonly MyContext _context;

    public DietProfileService(MyContext context) => _context = context;

    public async Task<IReadOnlyList<DietProfile>> GetProfilesAsync(int ownerUserId) =>
        await _context.DietProfiles.AsNoTracking()
            .Where(profile => profile.OwnerUserId == ownerUserId && profile.IsActive)
            .OrderBy(profile => profile.Id)
            .ToListAsync();

    public Task<DietProfile?> GetProfileAsync(int ownerUserId, int profileId) =>
        _context.DietProfiles.AsNoTracking()
            .FirstOrDefaultAsync(profile => profile.OwnerUserId == ownerUserId
                && profile.Id == profileId && profile.IsActive);

    public async Task<DietProfile> EnsureSelfProfileAsync(MyUser owner)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var profile = await _context.DietProfiles.FirstOrDefaultAsync(item =>
            item.OwnerUserId == owner.ItUserId && item.Relationship == SelfRelationship);

        if (profile != null)
        {
            await transaction.CommitAsync();
            return profile;
        }

        profile = new DietProfile
        {
            OwnerUserId = owner.ItUserId,
            FullName = string.IsNullOrWhiteSpace(owner.FullName) ? owner.UserName : owner.FullName.Trim(),
            Relationship = SelfRelationship,
            Gender = owner.gender,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.DietProfiles.Add(profile);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return profile;
    }

    public async Task<DietProfile?> CreateAsync(int ownerUserId, string fullName, string relationship, Gender gender, DateTime? birthDate)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(relationship)
            || fullName.Trim().Length > 200 || relationship.Trim().Length > 100)
            return null;

        if (!Enum.IsDefined(gender))
            return null;

        if (!await _context.MyUser.AnyAsync(user => user.ItUserId == ownerUserId))
            return null;

        var profile = new DietProfile
        {
            OwnerUserId = ownerUserId,
            FullName = fullName.Trim(),
            Relationship = relationship.Trim(),
            Gender = gender,
            BirthDate = birthDate,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.DietProfiles.Add(profile);
        await _context.SaveChangesAsync();
        return profile;
    }
}
