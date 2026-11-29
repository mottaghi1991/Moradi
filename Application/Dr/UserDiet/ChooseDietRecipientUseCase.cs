using Domain;
using Application.Users;

namespace Application.Dr;

public sealed class ChooseDietRecipientUseCase : IChooseDietRecipientUseCase
{
    private readonly IDiet _diet;
    private readonly IUserDiet _userDiet;
    private readonly IDietProfileService _profileService;
    private readonly IUser _users;

    public ChooseDietRecipientUseCase(IDiet diet, IUserDiet userDiet, IDietProfileService profileService, IUser users)
    {
        _diet = diet;
        _userDiet = userDiet;
        _profileService = profileService;
        _users = users;
    }

    public async Task<DietRecipientResolution> ResolveAsync(int userId, int dietId, int parentId, int? requestedProfileId, int? activeProfileId)
    {
        if (dietId <= 0)
            return new(ChooseDietRecipientOutcome.DietNotFound, null, null, null);

        var diet = await _diet.GetDietById(dietId);
        if (diet == null)
            return new(ChooseDietRecipientOutcome.DietNotFound, null, null, null);

        if (parentId != 0)
        {
            var validation = await ValidateParentAsync(userId, dietId, parentId, requestedProfileId);
            if (validation.Outcome != ChooseDietRecipientOutcome.Valid)
                return new(validation.Outcome, diet, null, null);
            var parent = validation.Parent!;
            var profile = parent.ProfileId.HasValue
                ? await _profileService.GetProfileAsync(userId, parent.ProfileId.Value)
                : null;
            return new(ChooseDietRecipientOutcome.Valid, diet, profile, parent);
        }

        if (requestedProfileId.HasValue)
        {
            var profile = await _profileService.GetProfileAsync(userId, requestedProfileId.Value);
            return profile == null
                ? new(ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned, diet, null, null)
                : new(ChooseDietRecipientOutcome.Valid, diet, profile, null);
        }

        if (activeProfileId.HasValue)
        {
            var activeProfile = await _profileService.GetProfileAsync(userId, activeProfileId.Value);
            if (activeProfile != null)
                return new(ChooseDietRecipientOutcome.Valid, diet, activeProfile, null);
        }

        var owner = await _users.GetUserByUserId(userId);
        if (owner == null)
            return new(ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned, diet, null, null);

        var selfProfile = await _profileService.EnsureSelfProfileAsync(owner);
        return new(ChooseDietRecipientOutcome.Valid, diet, selfProfile, null);
    }

    public async Task<ChooseDietRecipientOutcome> ValidateAsync(int userId, int dietId, int profileId, int parentId)
    {
        if (dietId <= 0 || await _diet.GetDietById(dietId) == null)
            return ChooseDietRecipientOutcome.DietNotFound;

        if (await _profileService.GetProfileAsync(userId, profileId) == null)
            return ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned;

        var parentValidation = await ValidateParentAsync(userId, dietId, parentId, profileId);
        if (parentValidation.Outcome != ChooseDietRecipientOutcome.Valid)
            return parentValidation.Outcome;

        return ChooseDietRecipientOutcome.Valid;
    }

    public async Task<(ChooseDietRecipientOutcome Outcome, Domain.Dr.UserDiet? Parent)> ValidateParentAsync(int userId, int dietId, int parentId, int? profileId)
    {
        if (parentId == 0)
            return (ChooseDietRecipientOutcome.Valid, null);

        var parent = await _userDiet.GetUserDietById(parentId);
        if (parent == null || parent.UserId != userId || parent.DietId != dietId
            || (profileId.HasValue && parent.ProfileId != profileId) || parent.Status != UserDietstatus.send)
            return (ChooseDietRecipientOutcome.ParentNotFoundOrNotAllowed, null);

        return (ChooseDietRecipientOutcome.Valid, parent);
    }
}
