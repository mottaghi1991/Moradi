using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Extensions;
using Application.Users;
using Domain.Dr;
using System.Globalization;

namespace Application.Dr
{
    public interface IDietManagementUseCase
    {
        Task<UserDietOverviewData?> Execute(int userId, int? activeProfileId);
        Task<ShowUserFormVM> BuildAsync(UserDiet order);
    }

    public sealed record UserDietOverviewData(IReadOnlyList<Domain.User.DietProfile> Profiles, Domain.User.DietProfile ActiveProfile, IEnumerable<ShowUserDietPanelVm> LegacyDiets, IEnumerable<ShowUserDietPanelVm> Diets);
    
    public sealed class DietManagementUseCase : IDietManagementUseCase
    {
        private readonly DietOverviewLogic _overview;
        private readonly AdminDietFormLogic _adminForm;
        public DietManagementUseCase(IUserService users, IDietProfileService profiles, IUserDietService userDiets,
            IUserAnswerService answers, IFileListService files)
        {
            _overview = new DietOverviewLogic(users, profiles, userDiets);
            _adminForm = new AdminDietFormLogic(userDiets, answers, files);
        }
        public Task<UserDietOverviewData?> Execute(int userId, int? activeProfileId) => _overview.Execute(userId, activeProfileId);
        public Task<ShowUserFormVM> BuildAsync(UserDiet order) => _adminForm.BuildAsync(order);
    }
    
    internal sealed class DietOverviewLogic
    {
        private readonly IUserService _users;
        private readonly IDietProfileService _profiles;
        private readonly IUserDietService _userDiets;
    
        public DietOverviewLogic(IUserService users, IDietProfileService profiles, IUserDietService userDiets)
        {
            _users = users;
            _profiles = profiles;
            _userDiets = userDiets;
        }
    
        public async Task<UserDietOverviewData?> Execute(int userId, int? activeProfileId)
        {
            var owner = await _users.GetUserByUserId(userId);
            if (owner == null)
                return null;
    
            var selfProfile = await _profiles.EnsureSelfProfileAsync(owner);
            var profiles = await _profiles.GetProfilesAsync(userId);
            var activeProfile = activeProfileId.HasValue
                ? await _profiles.GetProfileAsync(userId, activeProfileId.Value)
                : null;
            activeProfile ??= selfProfile;
    
            var legacyDiets = await _userDiets.GetLegacyDietsByUserId(userId);
            var diets = await _userDiets.GetAllDietsByProfileId(userId, activeProfile.Id);
    
            return new(profiles, activeProfile, legacyDiets, diets);
        }
    }
    
    internal sealed class AdminDietFormLogic
    {
        private readonly IUserDietService _diets;
        private readonly IUserAnswerService _answers;
        private readonly IFileListService _files;
    
        public AdminDietFormLogic(IUserDietService diets, IUserAnswerService answers, IFileListService files)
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
            UserDiet? previousForm = null;
            IEnumerable<ShowUserAnswerVM> previousAnswers = Array.Empty<ShowUserAnswerVM>();
            foreach (var diet in list)
            {
                var answers = await _answers.GetUserAnswerByUserIdAndUserDietId(order.UserId, diet.Id);
                if (diet.Id != order.Id && diet.CreateAt < order.CreateAt && diet.ProfileId == order.ProfileId
                    && (previousForm == null || diet.CreateAt > previousForm.CreateAt))
                {
                    previousForm = diet;
                    previousAnswers = answers;
                }
                var weight = answers
                    .Where(answer => answer.QuestionId is 6 or 111)
                    .OrderBy(answer => answer.QuestionId)
                    .Select(answer =>
                    {
                        var normalized = answer.Answer?.Trim()
                            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
                            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
                            .Replace('۸', '8').Replace('۹', '9').Replace('٫', '.')
                            .Replace(',', '.').Replace('/', '.');

                        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
                            return (decimal?)null;

                        // Some forms store weight as whole grams (for example, 83900 = 83.9 kg).
                        if (parsed > 500 && parsed <= 500000)
                            parsed /= 1000m;

                        return parsed > 0 && parsed <= 500 ? parsed : (decimal?)null;
                    })
                    .FirstOrDefault(parsed => parsed.HasValue);

                if (weight.HasValue)
                    points.Add((diet.CreateAt, diet.Id, weight.Value));
            }
            var orderedPoints = points.OrderBy(point => point.Date).ThenBy(point => point.Id).ToList();
            return new ShowUserFormVM
            {
                UserId = order.UserId,
                userDiets = list,
                UserFile = await _files.GetByUserDietAsync(order.Id, true),
                showUserAnswerVMs = await _answers.GetUserAnswerByUserIdAndUserDietId(order.UserId, order.Id),
                PreviousForm = previousForm,
                PreviousAnswers = previousAnswers,
                UserIfo = await _diets.GetUserInfoByuserDietId(order.Id),
                ProfileRelationship = order.Profile?.Relationship,
                CurrentForm = order,
                CurrentUserDietId = order.Id,
                WeightChartLabels = orderedPoints.Select(point => point.Date.ToPersian() + " (" + point.Id + ")").ToList(),
                WeightChartValues = orderedPoints.Select(point => point.Weight).ToList()
            };
        }
    }
}




