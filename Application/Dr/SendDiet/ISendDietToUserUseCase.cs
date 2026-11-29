namespace Application.Dr;

public interface ISendDietToUserUseCase
{
    Task<SendDietToUserResult> Execute(Domain.Dr.SendDiet sendDiet);
}

public enum SendDietToUserOutcome
{
    Sent,
    UserDietNotFound,
    SaveFailed
}

public sealed record SendDietToUserResult(SendDietToUserOutcome Outcome);
