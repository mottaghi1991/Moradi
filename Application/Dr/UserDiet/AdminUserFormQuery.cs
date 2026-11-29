using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Extensions;
using System.Globalization;
using Domain.Dr;

namespace Application.Dr;

public sealed class AdminUserFormQuery : IAdminUserFormQuery
{
    private readonly IUserDiet _diets;
    private readonly IUserAnswer _answers;
    private readonly IFileListService _files;

    public AdminUserFormQuery(IUserDiet diets, IUserAnswer answers, IFileListService files)
    {
        _diets = diets;
        _answers = answers;
        _files = files;
    }

    public async Task<ShowUserFormVM> BuildAsync(UserDiet order)
    {
        var list = (await _diets.GetAllParentAndChild(order.Id) ?? Enumerable.Empty<UserDiet>())
            .Append(order).GroupBy(diet => diet.Id).Select(group => group.First())
            .OrderByDescending(diet => diet.CreateAt).ToList();
        var points = new List<(DateTime Date, int Id, decimal Weight)>();
        foreach (var diet in list)
        {
            var answers = await _answers.GetUserAnswerByUserIdAndUserDietId(order.UserId, diet.Id);
            var answer = answers.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.QuestionText)
                && item.QuestionText.Contains("وزن", StringComparison.OrdinalIgnoreCase));
            var normalized = answer?.Answer?.Trim().Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3')
                .Replace('۴','4').Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
                .Replace('٫','.').Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var weight)
                && weight > 0 && weight <= 500)
                points.Add((diet.CreateAt, diet.Id, weight));
        }
        var orderedPoints = points.OrderBy(point => point.Date).ThenBy(point => point.Id).ToList();
        return new ShowUserFormVM
        {
            UserId = order.UserId,
            userDiets = list,
            UserFile = await _files.GetByUserDietAsync(order.Id, true),
            showUserAnswerVMs = await _answers.GetUserAnswerByUserIdAndUserDietId(order.UserId, order.Id),
            UserIfo = await _diets.GetUserInfoByuserDietId(order.Id),
            ProfileRelationship = order.Profile?.Relationship,
            CurrentForm = order,
            CurrentUserDietId = order.Id,
            WeightChartLabels = orderedPoints.Select(point => point.Date.ToPersian() + " (" + point.Id + ")").ToList(),
            WeightChartValues = orderedPoints.Select(point => point.Weight).ToList()
        };
    }
}
