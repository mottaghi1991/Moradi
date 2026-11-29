using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Domain;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Application.Dr;

public sealed class DietFormQuery : IDietFormQuery
{
    private readonly IQuestion _questions;
    private readonly IQuestionOptionService _options;
    private readonly IUserAnswer _answers;
    private readonly IDietProfileService _profiles;

    public DietFormQuery(IQuestion questions, IQuestionOptionService options, IUserAnswer answers, IDietProfileService profiles)
    {
        _questions = questions;
        _options = options;
        _answers = answers;
        _profiles = profiles;
    }

    public async Task<ShowQuestionToUserVM> BuildAsync(int userId, int dietId, string dietName, int parentId,
        int? profileId, string? profileName, string? profileRelationship, int? previousAnswersOrderId = null)
    {
        if (profileId.HasValue)
        {
            var profile = await _profiles.GetProfileAsync(userId, profileId.Value);
            if (profile != null)
            {
                profileName = profile.FullName;
                profileRelationship = profile.Relationship;
            }
        }

        var previousAnswers = previousAnswersOrderId.HasValue
            ? (await _answers.GetUserAnswerByUserIdAndUserDietId(userId, previousAnswersOrderId.Value))
                .Where(answer => !string.IsNullOrWhiteSpace(answer.Answer))
                .GroupBy(answer => answer.QuestionId)
                .ToDictionary(group => group.Key, group => group.First().Answer)
            : new Dictionary<int, string>();

        var questions = await _questions.GetQuestionByDietIdAsync(dietId, parentId == 0);
        var formQuestions = new List<DynamicQuestionVm>();
        foreach (var question in questions.OrderBy(question => question.Order))
        {
            var options = await _options.GetByQuestionIdAsync(question.Id);
            formQuestions.Add(new DynamicQuestionVm
            {
                QuestionId = question.Id,
                QuestionText = question.Name,
                FieldType = question.FieldType,
                Order = question.Order,
                IsRequired = question.IsRequired,
                DietId = dietId,
                Answer = question.FieldType != FieldType.file && previousAnswers.TryGetValue(question.Id, out var answer)
                    ? answer : string.Empty,
                Options = options.Select(option => new SelectListItem { Value = option.OptionText, Text = option.OptionText }).ToList()
            });
        }

        return new ShowQuestionToUserVM
        {
            DietId = dietId,
            DietName = dietName,
            parentId = parentId,
            ProfileId = profileId,
            ProfileName = profileName,
            ProfileRelationship = profileRelationship,
            Questions = formQuestions
        };
    }

    public async Task<string?> GetLegacyRecipientNameAsync(int userId, int userDietId)
    {
        var answers = await _answers.GetUserAnswerByUserIdAndUserDietId(userId, userDietId);
        return answers.FirstOrDefault(answer => answer.QuestionId == 1)?.Answer;
    }
}
