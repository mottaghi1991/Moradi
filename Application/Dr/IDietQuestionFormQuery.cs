using Application.Legacy.Dto.ViewModel.Dr;
using Domain.Dr;

namespace Application.Dr;

public interface IDietQuestionFormQuery
{
    Task<ShowQuestionToUserVM> BuildAsync(Diet diet, bool firstForm);
}
