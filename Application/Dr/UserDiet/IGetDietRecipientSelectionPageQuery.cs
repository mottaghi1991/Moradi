using Application.Legacy.Dto.ViewModel.User;

namespace Application.Dr;

public interface IGetDietRecipientSelectionPageQuery
{
    Task<DietRecipientSelectionPageResult> ExecuteAsync(int userId, int dietId, int parentId, int? activeProfileId);
}

public sealed record DietRecipientSelectionPageResult(
    DietRecipientSelectionPageOutcome Outcome,
    DietRecipientSelectionVm? Model);

public enum DietRecipientSelectionPageOutcome
{
    Ready,
    InvalidDietId,
    DietNotFound,
    ProfilesNotFound,
    ParentNotAllowed,
    ParentWithoutProfile
}
