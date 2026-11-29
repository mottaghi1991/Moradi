using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Application.Dr;

public sealed class DietQuestionFormQuery : IDietQuestionFormQuery
{
    private readonly IQuestion _questions;
    private readonly IQuestionOptionService _options;
    public DietQuestionFormQuery(IQuestion questions, IQuestionOptionService options) { _questions = questions; _options = options; }

    public async Task<ShowQuestionToUserVM> BuildAsync(Diet diet, bool firstForm)
    {
        var mapped = new List<DynamicQuestionVm>();
        foreach (var question in (await _questions.GetQuestionByDietIdAsync(diet.Id, firstForm)).OrderBy(item => item.Order))
        {
            var options = await _options.GetByQuestionIdAsync(question.Id);
            mapped.Add(new DynamicQuestionVm
            {
                QuestionId = question.Id, QuestionText = question.Name, FieldType = question.FieldType,
                Order = question.Order, IsRequired = question.IsRequired, DietId = diet.Id, Answer = string.Empty,
                Options = options.Select(option => new SelectListItem { Value = option.Id.ToString(), Text = option.OptionText }).ToList()
            });
        }
        return new ShowQuestionToUserVM { DietId = diet.Id, DietName = diet.Name, Questions = mapped };
    }
}
