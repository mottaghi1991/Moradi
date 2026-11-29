using Application.Legacy.Dto.ViewModel.User;

namespace Application.Dr;

public sealed class GetDietRecipientSelectionPageQuery : IGetDietRecipientSelectionPageQuery
{
    private readonly IDiet _diets;
    private readonly IGetDietProfilePageQuery _profiles;
    private readonly IChooseDietRecipientUseCase _recipients;
    private readonly IDietProfileService _profileService;

    public GetDietRecipientSelectionPageQuery(
        IDiet diets,
        IGetDietProfilePageQuery profiles,
        IChooseDietRecipientUseCase recipients,
        IDietProfileService profileService)
    {
        _diets = diets;
        _profiles = profiles;
        _recipients = recipients;
        _profileService = profileService;
    }

    public async Task<DietRecipientSelectionPageResult> ExecuteAsync(int userId, int dietId, int parentId, int? activeProfileId)
    {
        if (dietId <= 0)
            return new(DietRecipientSelectionPageOutcome.InvalidDietId, null);

        var diet = await _diets.GetDietById(dietId);
        if (diet == null)
            return new(DietRecipientSelectionPageOutcome.DietNotFound, null);

        var profilePage = await _profiles.Execute(userId);
        if (profilePage == null)
            return new(DietRecipientSelectionPageOutcome.ProfilesNotFound, null);

        if (parentId != 0)
        {
            var parentCheck = await _recipients.ValidateParentAsync(userId, dietId, parentId, null);
            if (parentCheck.Outcome != ChooseDietRecipientOutcome.Valid)
                return new(DietRecipientSelectionPageOutcome.ParentNotAllowed, null);

            var parent = parentCheck.Parent!;
            if (!parent.ProfileId.HasValue)
                return new(DietRecipientSelectionPageOutcome.ParentWithoutProfile, null);

            var profile = await _profileService.GetProfileAsync(userId, parent.ProfileId.Value);
            if (profile == null)
                return new(DietRecipientSelectionPageOutcome.ParentNotAllowed, null);

            return new(DietRecipientSelectionPageOutcome.Ready, new DietRecipientSelectionVm
            {
                DietId = dietId,
                DietName = diet.Name,
                ParentId = parentId,
                Profiles = new[] { profile },
                SelectedProfileId = profile.Id,
                IsFollowUp = true
            });
        }

        var selectedProfileId = profilePage.SelfProfile.Id;
        if (activeProfileId.HasValue && profilePage.Profiles.Any(x => x.Id == activeProfileId.Value))
            selectedProfileId = activeProfileId.Value;

        return new(DietRecipientSelectionPageOutcome.Ready, new DietRecipientSelectionVm
        {
            DietId = dietId,
            DietName = diet.Name,
            ParentId = parentId,
            Profiles = profilePage.Profiles,
            SelectedProfileId = selectedProfileId
        });
    }
}
