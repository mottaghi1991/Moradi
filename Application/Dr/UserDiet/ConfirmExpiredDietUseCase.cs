using Domain;
using Domain.Dr;

namespace Application.Dr;

public sealed class ConfirmExpiredDietUseCase : IConfirmExpiredDietUseCase
{
    private readonly IUserDiet _userDiet;
    private readonly IQuestion _question;
    private readonly IUserAnswer _userAnswer;

    public ConfirmExpiredDietUseCase(IUserDiet userDiet, IQuestion question, IUserAnswer userAnswer)
    {
        _userDiet = userDiet;
        _question = question;
        _userAnswer = userAnswer;
    }

    public async Task<ConfirmExpiredDietResult> ExecuteAsync(int userId, int userDietId)
    {
        var review = await ReviewAsync(userId, userDietId);
        if (review.Outcome != ConfirmExpiredDietOutcome.ReadyForReview)
            return review;
        var order = review.Order!;

        var isInitialForm = order.ParentId == 0;
        var weightQuestionId = isInitialForm ? 6 : 111;
        var questions = await _question.GetQuestionByDietIdAsync(order.DietId, isInitialForm);
        if (!questions.Any(question => question.Id == weightQuestionId))
            return new(ConfirmExpiredDietOutcome.WeightQuestionMissing, WeightQuestionId: weightQuestionId);

        await _userAnswer.ClearAnswerAsync(userId, order.Id, weightQuestionId);
        return new(
            ConfirmExpiredDietOutcome.Confirmed,
            order.DietId,
            order.ParentId,
            order.ProfileId,
            weightQuestionId);
    }

    public async Task<ConfirmExpiredDietResult> ReviewAsync(int userId, int userDietId)
    {
        var order = await _userDiet.GetUserDietById(userDietId);
        if (order == null || order.UserId != userId)
            return new(ConfirmExpiredDietOutcome.NotFoundOrNotOwned);
        if (order.Status != UserDietstatus.FillForm)
            return new(ConfirmExpiredDietOutcome.NoLongerFillForm);
        if (order.CreateAt > DateTime.UtcNow.AddHours(-48))
            return new(ConfirmExpiredDietOutcome.StillWithinReviewWindow);

        return new(ConfirmExpiredDietOutcome.ReadyForReview, Order: order);
    }
}
