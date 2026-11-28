using Domain;

namespace Application.Dr;

public sealed class ChooseDietRecipientUseCase : IChooseDietRecipientUseCase
{
    private readonly IDiet _diet;
    private readonly IUserDiet _userDiet;
    private readonly IDietProfileService _profileService;

    public ChooseDietRecipientUseCase(IDiet diet, IUserDiet userDiet, IDietProfileService profileService)
    {
        _diet = diet;
        _userDiet = userDiet;
        _profileService = profileService;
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
