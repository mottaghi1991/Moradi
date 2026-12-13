using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Users;
using Application.Files;
using Domain.Dr;
using Domain;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Application.Dr
{
    public interface IDietIntakeUseCase
    {
        Task<DietRecipientSelectionPageResult> ExecuteAsync(int userId, int dietId, int parentId, int? activeProfileId);
        Task<DietRecipientResolution> ResolveAsync(int userId, int dietId, int parentId, int? requestedProfileId, int? activeProfileId);
        Task<ChooseDietRecipientOutcome> ValidateAsync(int userId, int dietId, int profileId, int parentId);
        Task<(ChooseDietRecipientOutcome Outcome, Domain.Dr.UserDiet? Parent)> ValidateParentAsync(int userId, int dietId, int parentId, int? profileId);
        Task<DietEntryFormResult> ExecuteAsync(int userId, int dietId, string dietName, int parentId, int? profileId, string? profileName, string? profileRelationship, int? approvedExpiredOrderId);
        Task<ShowQuestionToUserVM> BuildAsync(int userId, int dietId, string dietName, int parentId, int? profileId, string? profileName, string? profileRelationship, int? previousAnswersOrderId = null);
        Task<string?> GetLegacyRecipientNameAsync(int userId, int userDietId);
        DietAnswerUploadValidation ValidateUploads(ShowQuestionToUserVM form);
        Task<SubmitDietAnswersPreparation> PrepareAsync(ShowQuestionToUserVM form, int userId);
        Task<SubmitDietAnswersResult> ExecuteAsync(ShowQuestionToUserVM form, int userId, string? recipientName);
    }

    public sealed record DietRecipientResolution(ChooseDietRecipientOutcome Outcome, Domain.Dr.Diet? Diet, Domain.User.DietProfile? Profile, Domain.Dr.UserDiet? Parent);
    public enum ChooseDietRecipientOutcome { Valid, DietNotFound, ProfileNotFoundOrNotOwned, ParentNotFoundOrNotAllowed }
    public sealed record DietRecipientSelectionPageResult(DietRecipientSelectionPageOutcome Outcome, DietRecipientSelectionVm? Model);
    public enum DietRecipientSelectionPageOutcome { Ready, InvalidDietId, DietNotFound, ProfilesNotFound, ParentNotAllowed, ParentWithoutProfile }
    public enum DietEntryAction { ContinueForm, ShowLastDiet, StartFollowUp }
    public sealed record DietEntryDecision(DietEntryAction Action, int? ParentDietId = null, int? ApprovedExpiredOrderId = null, bool HasExistingDiet = false);
    public sealed record DietEntryFormResult(DietEntryDecision Decision, ShowQuestionToUserVM? Form);
    public enum DietAnswerUploadValidation { Valid, TooLarge, InvalidFile }
    public sealed record SubmitDietAnswersPreparation(SubmitDietAnswersOutcome Outcome, string? RecipientName = null);
    public enum SubmitDietAnswersOutcome { ParentOrderNotFoundOrNotAllowed, ProfileNotFoundOrNotOwned, Prepared, Saved, Failed }
    public sealed record SubmitDietAnswersResult(SubmitDietAnswersOutcome Outcome, Domain.Dr.UserDiet? UserDiet = null, bool IsDuplicate = false);
    
    public sealed class DietIntakeUseCase : IDietIntakeUseCase
    {
        private readonly DietRecipientSelectionLogic _recipientPage;
        private readonly DietRecipientLogic _recipient;
        private readonly DietEntryFormLogic _entryForm;
        private readonly DietFormLogic _form;
        private readonly DietAnswerSubmissionLogic _answers;
    
        public DietIntakeUseCase(IDietService diets, IUserDietService userDiets, IDietProfileService profiles, IUserService users,
            DietProfileUseCase profilePage, IQuestionService questions, IQuestionOptionService options, IUserAnswerService answers)
        {
            _recipient = new DietRecipientLogic(diets, userDiets, profiles, users);
            _recipientPage = new DietRecipientSelectionLogic(diets, profilePage, _recipient, profiles);
            var entry = new DietEntryLogic(userDiets);
            _form = new DietFormLogic(questions, options, answers, profiles);
            _entryForm = new DietEntryFormLogic(entry, _form);
            _answers = new DietAnswerSubmissionLogic(userDiets, profiles);
        }
    
        public Task<DietRecipientSelectionPageResult> ExecuteAsync(int userId, int dietId, int parentId, int? activeProfileId) =>
            _recipientPage.ExecuteAsync(userId, dietId, parentId, activeProfileId);
        public Task<DietRecipientResolution> ResolveAsync(int userId, int dietId, int parentId, int? requestedProfileId, int? activeProfileId) =>
            _recipient.ResolveAsync(userId, dietId, parentId, requestedProfileId, activeProfileId);
        public Task<ChooseDietRecipientOutcome> ValidateAsync(int userId, int dietId, int profileId, int parentId) =>
            _recipient.ValidateAsync(userId, dietId, profileId, parentId);
        public Task<(ChooseDietRecipientOutcome Outcome, Domain.Dr.UserDiet? Parent)> ValidateParentAsync(int userId, int dietId, int parentId, int? profileId) =>
            _recipient.ValidateParentAsync(userId, dietId, parentId, profileId);
        public Task<DietEntryFormResult> ExecuteAsync(int userId, int dietId, string dietName, int parentId, int? profileId,
            string? profileName, string? profileRelationship, int? approvedExpiredOrderId) =>
            _entryForm.ExecuteAsync(userId, dietId, dietName, parentId, profileId, profileName, profileRelationship, approvedExpiredOrderId);
        public Task<ShowQuestionToUserVM> BuildAsync(int userId, int dietId, string dietName, int parentId, int? profileId,
            string? profileName, string? profileRelationship, int? previousAnswersOrderId = null) =>
            _form.BuildAsync(userId, dietId, dietName, parentId, profileId, profileName, profileRelationship, previousAnswersOrderId);
        public Task<string?> GetLegacyRecipientNameAsync(int userId, int userDietId) => _form.GetLegacyRecipientNameAsync(userId, userDietId);
        public DietAnswerUploadValidation ValidateUploads(ShowQuestionToUserVM form) => _answers.ValidateUploads(form);
        public Task<SubmitDietAnswersPreparation> PrepareAsync(ShowQuestionToUserVM form, int userId) => _answers.PrepareAsync(form, userId);
        public Task<SubmitDietAnswersResult> ExecuteAsync(ShowQuestionToUserVM form, int userId, string? recipientName) =>
            _answers.ExecuteAsync(form, userId, recipientName);
    }
    
    internal sealed class DietRecipientLogic
    {
        private readonly IDietService _diet;
        private readonly IUserDietService _userDiet;
        private readonly IDietProfileService _profileService;
        private readonly IUserService _users;
    
        public DietRecipientLogic(IDietService diet, IUserDietService userDiet, IDietProfileService profileService, IUserService users)
        {
            _diet = diet;
            _userDiet = userDiet;
            _profileService = profileService;
            _users = users;
        }
    
        public async Task<DietRecipientResolution> ResolveAsync(int userId, int dietId, int parentId, int? requestedProfileId, int? activeProfileId)
        {
            if (dietId <= 0)
                return new(ChooseDietRecipientOutcome.DietNotFound, null, null, null);
    
            var diet = await _diet.GetDietById(dietId);
            if (diet == null)
                return new(ChooseDietRecipientOutcome.DietNotFound, null, null, null);
    
            if (parentId != 0)
            {
                var validation = await ValidateParentAsync(userId, dietId, parentId, requestedProfileId);
                if (validation.Outcome != ChooseDietRecipientOutcome.Valid)
                    return new(validation.Outcome, diet, null, null);
                var parent = validation.Parent!;
                var profile = parent.ProfileId.HasValue
                    ? await _profileService.GetProfileAsync(userId, parent.ProfileId.Value)
                    : null;
                return new(ChooseDietRecipientOutcome.Valid, diet, profile, parent);
            }
    
            if (requestedProfileId.HasValue)
            {
                var profile = await _profileService.GetProfileAsync(userId, requestedProfileId.Value);
                return profile == null
                    ? new(ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned, diet, null, null)
                    : new(ChooseDietRecipientOutcome.Valid, diet, profile, null);
            }
    
            if (activeProfileId.HasValue)
            {
                var activeProfile = await _profileService.GetProfileAsync(userId, activeProfileId.Value);
                if (activeProfile != null)
                    return new(ChooseDietRecipientOutcome.Valid, diet, activeProfile, null);
            }
    
            var owner = await _users.GetUserByUserId(userId);
            if (owner == null)
                return new(ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned, diet, null, null);
    
            var selfProfile = await _profileService.EnsureSelfProfileAsync(owner);
            return new(ChooseDietRecipientOutcome.Valid, diet, selfProfile, null);
        }
    
        public async Task<ChooseDietRecipientOutcome> ValidateAsync(int userId, int dietId, int profileId, int parentId)
        {
            if (dietId <= 0 || await _diet.GetDietById(dietId) == null)
                return ChooseDietRecipientOutcome.DietNotFound;
    
            if (await _profileService.GetProfileAsync(userId, profileId) == null)
                return ChooseDietRecipientOutcome.ProfileNotFoundOrNotOwned;
    
            var parentValidation = await ValidateParentAsync(userId, dietId, parentId, profileId);
            if (parentValidation.Outcome != ChooseDietRecipientOutcome.Valid)
                return parentValidation.Outcome;
    
            return ChooseDietRecipientOutcome.Valid;
        }
    
        public async Task<(ChooseDietRecipientOutcome Outcome, Domain.Dr.UserDiet? Parent)> ValidateParentAsync(int userId, int dietId, int parentId, int? profileId)
        {
            if (parentId == 0)
                return (ChooseDietRecipientOutcome.Valid, null);
    
            var parent = await _userDiet.GetUserDietById(parentId);
            if (parent == null || parent.UserId != userId || parent.DietId != dietId
                || (profileId.HasValue && parent.ProfileId != profileId) || parent.Status != UserDietstatus.send)
                return (ChooseDietRecipientOutcome.ParentNotFoundOrNotAllowed, null);
    
            return (ChooseDietRecipientOutcome.Valid, parent);
        }
    }
    
    internal sealed class DietRecipientSelectionLogic
    {
        private readonly IDietService _diets;
        private readonly DietProfileUseCase _profiles;
        private readonly DietRecipientLogic _recipients;
        private readonly IDietProfileService _profileService;
    
        public DietRecipientSelectionLogic(
            IDietService diets,
            DietProfileUseCase profiles,
            DietRecipientLogic recipients,
            IDietProfileService profileService)
        {
            _diets = diets;
            _profiles = profiles;
            _recipients = recipients;
            _profileService = profileService;
        }
    
        public async Task<DietRecipientSelectionPageResult> ExecuteAsync(int userId, int dietId, int parentId, int? activeProfileId)
        {
            if (dietId <= 0)
                return new(DietRecipientSelectionPageOutcome.InvalidDietId, null);
    
            var diet = await _diets.GetDietById(dietId);
            if (diet == null)
                return new(DietRecipientSelectionPageOutcome.DietNotFound, null);
    
            var profilePage = await _profiles.GetPageAsync(userId);
            if (profilePage == null)
                return new(DietRecipientSelectionPageOutcome.ProfilesNotFound, null);
    
            if (parentId != 0)
            {
                var parentCheck = await _recipients.ValidateParentAsync(userId, dietId, parentId, null);
                if (parentCheck.Outcome != ChooseDietRecipientOutcome.Valid)
                    return new(DietRecipientSelectionPageOutcome.ParentNotAllowed, null);
    
                var parent = parentCheck.Parent!;
                if (!parent.ProfileId.HasValue)
                    return new(DietRecipientSelectionPageOutcome.ParentWithoutProfile, null);
    
                var profile = await _profileService.GetProfileAsync(userId, parent.ProfileId.Value);
                if (profile == null)
                    return new(DietRecipientSelectionPageOutcome.ParentNotAllowed, null);
    
                return new(DietRecipientSelectionPageOutcome.Ready, new DietRecipientSelectionVm
                {
                    DietId = dietId,
                    DietName = diet.Name,
                    ParentId = parentId,
                    Profiles = new[] { profile },
                    SelectedProfileId = profile.Id,
                    IsFollowUp = true
                });
            }
    
            var selectedProfileId = profilePage.SelfProfile.Id;
            if (activeProfileId.HasValue && profilePage.Profiles.Any(x => x.Id == activeProfileId.Value))
                selectedProfileId = activeProfileId.Value;
    
            return new(DietRecipientSelectionPageOutcome.Ready, new DietRecipientSelectionVm
            {
                DietId = dietId,
                DietName = diet.Name,
                ParentId = parentId,
                Profiles = profilePage.Profiles,
                SelectedProfileId = selectedProfileId
            });
        }
    }
    
    internal sealed class DietEntryLogic
    {
        private readonly IUserDietService _userDiet;
    
        public DietEntryLogic(IUserDietService userDiet) => _userDiet = userDiet;
    
        public async Task<DietEntryDecision> ResolveAsync(
            int userId,
            int dietId,
            int? profileId,
            string? profileName,
            int parentId,
            int? approvedExpiredOrderId)
        {
            var orders = parentId == 0
                ? (await _userDiet.GetAllDietsByUserIdAndDietId(userId, dietId, profileId, profileName)).ToList()
                : new List<UserDiet>();
            var cutoff = DateTime.UtcNow.AddHours(-48);
    
            var approvedExpiredOrder = approvedExpiredOrderId.HasValue
                ? await _userDiet.GetUserDietById(approvedExpiredOrderId.Value)
                : null;
            var hasApprovedExpiredOrder = approvedExpiredOrder != null
                && approvedExpiredOrder.UserId == userId
                && approvedExpiredOrder.DietId == dietId
                && approvedExpiredOrder.ParentId == parentId
                && approvedExpiredOrder.ProfileId == profileId
                && approvedExpiredOrder.Status == UserDietstatus.FillForm
                && approvedExpiredOrder.CreateAt <= cutoff
                && (parentId != 0 || orders.Any(order => order.Id == approvedExpiredOrder.Id));
    
            if (parentId != 0)
                return new(DietEntryAction.ContinueForm, ApprovedExpiredOrderId: hasApprovedExpiredOrder
                    ? approvedExpiredOrder!.Id
                    : null);
    
            var latestUnpaid = orders
                .Where(order => order.Status == UserDietstatus.FillForm)
                .OrderByDescending(order => order.CreateAt)
                .FirstOrDefault();
            var hasRecentUnpaid = latestUnpaid != null && latestUnpaid.CreateAt > cutoff;
            var hasExpiredUnpaid = orders.Any(order =>
                order.Status == UserDietstatus.FillForm && order.CreateAt <= cutoff);
            var hasPaidAwaitingDelivery = orders.Any(order => order.Status == UserDietstatus.Pay);
    
            if (hasRecentUnpaid || hasPaidAwaitingDelivery || (hasExpiredUnpaid && !hasApprovedExpiredOrder))
                return new(DietEntryAction.ShowLastDiet);
    
            var previousDiet = orders
                .Where(order => order.Status == UserDietstatus.send)
                .OrderByDescending(order => order.CreateAt)
                .FirstOrDefault();
            if (previousDiet != null)
                return new(DietEntryAction.StartFollowUp, previousDiet.Id);
    
            if (orders.Any(order => order.Status != UserDietstatus.FillForm || order.CreateAt > cutoff))
                return new(DietEntryAction.ShowLastDiet);
    
            var hasExistingDiet = await _userDiet.UserHasDiet(userId, dietId, profileId);
            return new(
                DietEntryAction.ContinueForm,
                ApprovedExpiredOrderId: hasApprovedExpiredOrder ? approvedExpiredOrder!.Id : null,
                HasExistingDiet: hasExistingDiet);
        }
    }
    
    internal sealed class DietEntryFormLogic
    {
        private readonly DietEntryLogic _entry;
        private readonly DietFormLogic _form;
    
        public DietEntryFormLogic(DietEntryLogic entry, DietFormLogic form)
        {
            _entry = entry;
            _form = form;
        }
    
        public async Task<DietEntryFormResult> ExecuteAsync(int userId, int dietId, string dietName, int parentId,
            int? profileId, string? profileName, string? profileRelationship, int? approvedExpiredOrderId)
        {
            var decision = await _entry.ResolveAsync(userId, dietId, profileId, profileName, parentId, approvedExpiredOrderId);
            if (decision.Action != DietEntryAction.ContinueForm)
                return new(decision, null);
    
            var form = await _form.BuildAsync(userId, dietId, dietName, parentId, profileId, profileName,
                profileRelationship, decision.ApprovedExpiredOrderId);
            return new(decision, form);
        }
    }
    
    internal sealed class DietFormLogic
    {
        private readonly IQuestionService _questions;
        private readonly IQuestionOptionService _options;
        private readonly IUserAnswerService _answers;
        private readonly IDietProfileService _profiles;
    
        public DietFormLogic(IQuestionService questions, IQuestionOptionService options, IUserAnswerService answers, IDietProfileService profiles)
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
                    Concept = question.Concept,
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
    
    internal sealed class DietAnswerSubmissionLogic
    {
        private readonly IUserDietService _userDiet;
        private readonly IDietProfileService _profileService;
    
        public DietAnswerSubmissionLogic(IUserDietService userDiet, IDietProfileService profileService)
        {
            _userDiet = userDiet;
            _profileService = profileService;
        }
    
        public async Task<SubmitDietAnswersPreparation> PrepareAsync(ShowQuestionToUserVM form, int userId)
        {
            var parentId = form.parentId.GetValueOrDefault();
            if (parentId != 0)
            {
                var parent = await _userDiet.GetUserDietById(parentId);
                if (parent == null || parent.UserId != userId || parent.DietId != form.DietId
                    || parent.Status != UserDietstatus.send)
                    return new(SubmitDietAnswersOutcome.ParentOrderNotFoundOrNotAllowed);
    
                form.ProfileId = parent.ProfileId;
                return new(SubmitDietAnswersOutcome.Prepared);
            }
            else
            {
                if (!form.ProfileId.HasValue)
                    return new(SubmitDietAnswersOutcome.ProfileNotFoundOrNotOwned);
    
                var profile = await _profileService.GetProfileAsync(userId, form.ProfileId.Value);
                if (profile == null)
                    return new(SubmitDietAnswersOutcome.ProfileNotFoundOrNotOwned);
    
                return new(SubmitDietAnswersOutcome.Prepared, profile.FullName);
            }
        }
    
        public DietAnswerUploadValidation ValidateUploads(ShowQuestionToUserVM form)
        {
            var files = form.Questions?
                .Where(question => question.Attachments != null)
                .SelectMany(question => question.Attachments!)
                .ToList() ?? new List<IUploadedFile>();
    
            if (FileTools.GetAllSize(files) > 2L * 1024 * 1024)
                return DietAnswerUploadValidation.TooLarge;
            return FileTools.IsValidUploadedFile(files)
                ? DietAnswerUploadValidation.Valid
                : DietAnswerUploadValidation.InvalidFile;
        }
    
        public async Task<SubmitDietAnswersResult> ExecuteAsync(ShowQuestionToUserVM form, int userId, string? recipientName)
        {
            if (form.parentId.GetValueOrDefault() == 0)
            {
                form.Questions.Insert(0, new DynamicQuestionVm
                {
                    DietId = form.DietId,
                    Answer = recipientName ?? string.Empty,
                    QuestionId = 1,
                    Concept = QuestionConcept.FullName,
                    IsRequired = true
                });
            }
    
            var result = await _userDiet.InsertAnswerAsync(form, userId);
            if (result.UserDiet == null)
                return new(SubmitDietAnswersOutcome.Failed);
    
            return new(SubmitDietAnswersOutcome.Saved, result.UserDiet, result.IsDuplicate);
        }
    }
}


