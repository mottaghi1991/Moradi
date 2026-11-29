using Application.Legacy.Dto.ViewModel.Dr;

namespace Application.Dr;

public interface IGetDietEntryFormUseCase
{
    Task<DietEntryFormResult> ExecuteAsync(int userId, int dietId, string dietName, int parentId,
        int? profileId, string? profileName, string? profileRelationship, int? approvedExpiredOrderId);
}

public sealed record DietEntryFormResult(DietEntryDecision Decision, ShowQuestionToUserVM? Form);
