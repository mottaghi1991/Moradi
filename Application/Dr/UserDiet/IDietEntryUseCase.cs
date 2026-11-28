namespace Application.Dr;

public interface IDietEntryUseCase
{
    Task<DietEntryDecision> ResolveAsync(
        int userId,
        int dietId,
        int? profileId,
        string? profileName,
        int parentId,
        int? approvedExpiredOrderId);
}

public enum DietEntryAction
{
    ContinueForm,
    ShowLastDiet,
    StartFollowUp
}

public sealed record DietEntryDecision(
    DietEntryAction Action,
    int? ParentDietId = null,
    int? ApprovedExpiredOrderId = null,
    bool HasExistingDiet = false);
