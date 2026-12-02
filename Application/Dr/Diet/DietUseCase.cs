using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Application.Dr;

public sealed class DietUseCase
{
    private readonly IDietService _diets;
    private readonly IQuestionService _questions;
    private readonly IQuestionOptionService _options;

    public DietUseCase(IDietService diets, IQuestionService questions, IQuestionOptionService options)
    {
        _diets = diets;
        _questions = questions;
        _options = options;
    }

    public async Task<DietQuestionAdminPageData?> GetQuestionAdminPageAsync(int dietId, bool firstForm)
    {
        var diet = await _diets.GetDietById(dietId);
        if (diet == null)
            return null;

        return new(diet, await _questions.GetAllAsync(),
            await _questions.GetDietQuestionByDietIdAsync(dietId, firstForm));
    }

    public async Task<DietQuestionUpdateOutcome> UpdateDietQuestionsAsync(
        int dietId, IReadOnlyCollection<int>? questionIds, bool firstForm)
    {
        if (dietId <= 0 || questionIds == null)
            return DietQuestionUpdateOutcome.Invalid;

        return await _diets.UpdateDietQuestionsAsync(dietId, questionIds.ToList(), firstForm)
            ? DietQuestionUpdateOutcome.Saved
            : DietQuestionUpdateOutcome.Failed;
    }

    public async Task<ShowQuestionToUserVM?> GetQuestionFormAsync(int dietId, bool firstForm)
    {
        if (dietId <= 0)
            return null;

        var diet = await _diets.GetDietById(dietId);
        if (diet == null)
            return null;

        var mapped = new List<DynamicQuestionVm>();
        foreach (var question in (await _questions.GetQuestionByDietIdAsync(diet.Id, firstForm)).OrderBy(item => item.Order))
        {
            var options = await _options.GetByQuestionIdAsync(question.Id);
            mapped.Add(new DynamicQuestionVm
            {
                QuestionId = question.Id,
                QuestionText = question.Name,
                FieldType = question.FieldType,
                Concept = question.Concept,
                Order = question.Order,
                IsRequired = question.IsRequired,
                DietId = diet.Id,
                Answer = string.Empty,
                Options = options.Select(option => new SelectListItem { Value = option.Id.ToString(), Text = option.OptionText }).ToList()
            });
        }

        return new ShowQuestionToUserVM { DietId = diet.Id, DietName = diet.Name, Questions = mapped };
    }
}

public sealed record DietQuestionAdminPageData(
    Diet Diet,
    IEnumerable<Question> Questions,
    IEnumerable<DietQuestion> DietQuestions);

public enum DietQuestionUpdateOutcome
{
    Invalid,
    Failed,
    Saved
}
