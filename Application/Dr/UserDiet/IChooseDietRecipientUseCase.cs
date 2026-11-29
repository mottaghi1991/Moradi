namespace Application.Dr;

public interface IChooseDietRecipientUseCase
{
    Task<ChooseDietRecipientOutcome> ValidateAsync(int userId, int dietId, int profileId, int parentId);
    Task<(ChooseDietRecipientOutcome Outcome, Domain.Dr.UserDiet? Parent)> ValidateParentAsync(int userId, int dietId, int parentId, int? profileId);
    Task<DietRecipientResolution> ResolveAsync(int userId, int dietId, int parentId, int? requestedProfileId, int? activeProfileId);
}

public sealed record DietRecipientResolution(
    ChooseDietRecipientOutcome Outcome,
    Domain.Dr.Diet? Diet,
    Domain.User.DietProfile? Profile,
    Domain.Dr.UserDiet? Parent);

public enum ChooseDietRecipientOutcome
{
    Valid,
    DietNotFound,
    ProfileNotFoundOrNotOwned,
    ParentNotFoundOrNotAllowed
}
