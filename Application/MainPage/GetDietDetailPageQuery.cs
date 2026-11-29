using Application.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;

namespace Application.MainPage;

public sealed class GetDietDetailPageQuery : IGetDietDetailPageQuery
{
    private readonly IDiet _diet;
    private readonly IComment _comments;

    public GetDietDetailPageQuery(IDiet diet, IComment comments)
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
