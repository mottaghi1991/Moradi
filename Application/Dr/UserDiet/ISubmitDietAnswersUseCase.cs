using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.Dr;

namespace Application.Dr;

public interface ISubmitDietAnswersUseCase
{
    DietAnswerUploadValidation ValidateUploads(ShowQuestionToUserVM form);
    Task<SubmitDietAnswersPreparation> PrepareAsync(ShowQuestionToUserVM form, int userId);
    Task<SubmitDietAnswersResult> ExecuteAsync(ShowQuestionToUserVM form, int userId, string? recipientName);
}

public enum DietAnswerUploadValidation
{
    Valid,
    TooLarge,
    InvalidFile
}

public sealed record SubmitDietAnswersPreparation(
    SubmitDietAnswersOutcome Outcome,
    string? RecipientName = null);

public enum SubmitDietAnswersOutcome
{
    ParentOrderNotFoundOrNotAllowed,
    ProfileNotFoundOrNotOwned,
    Prepared,
    Saved,
    Failed
}

public sealed record SubmitDietAnswersResult(
    SubmitDietAnswersOutcome Outcome,
    Domain.Dr.UserDiet? UserDiet = null,
    bool IsDuplicate = false);
