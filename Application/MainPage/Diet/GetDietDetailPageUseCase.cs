using Application.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;

namespace Application.MainPage;

public sealed class GetDietDetailPageUseCase : IGetDietDetailPageUseCase
{
    private readonly IDietService _diet;
    private readonly ICommentService _comments;

    public GetDietDetailPageUseCase(IDietService diet, ICommentService comments)
    {
        _diet = diet;
        _comments = comments;
    }

    public async Task<ShowDietDetailVm?> ExecuteAsync(int dietId)
    {
        var diet = await _diet.GetDietById(dietId);
        if (diet == null)
            return null;

        return new ShowDietDetailVm
        {
            diet = diet,
            comments = await _comments.GetCommentsByDietId(dietId)
        };
    }
}
