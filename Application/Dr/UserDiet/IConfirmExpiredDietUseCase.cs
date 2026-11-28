namespace Application.Dr;

public interface IConfirmExpiredDietUseCase
{
    Task<ConfirmExpiredDietResult> ReviewAsync(int userId, int userDietId);
    Task<ConfirmExpiredDietResult> ExecuteAsync(int userId, int userDietId);
}

public enum ConfirmExpiredDietOutcome
{
    NotFoundOrNotOwned,
    NoLongerFillForm,
    StillWithinReviewWindow,
    ReadyForReview,
    WeightQuestionMissing,
    Confirmed
}

public sealed record ConfirmExpiredDietResult(
    ConfirmExpiredDietOutcome Outcome,
    int DietId = 0,
    int ParentId = 0,
    int? ProfileId = null,
    int WeightQuestionId = 0,
    Domain.Dr.UserDiet? Order = null);
