using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Dr;
using Application.Users;
using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebStore.Base;

namespace DrMoradi.Areas.UserPanel.Controllers
{
    [Area(AreaName.UserPanel)]
    [Authorize]
    public class UserDietController : BaseController
    {
        private readonly IQuestion _question;
        private readonly IUser _User;
        private readonly IDietProfileService _profileService;
        private readonly IDietEntryUseCase _dietEntry;
        private readonly IConfirmExpiredDietUseCase _confirmExpiredDiet;
        private readonly ISubmitDietAnswersUseCase _submitDietAnswers;
        private readonly IChooseDietRecipientUseCase _chooseDietRecipient;
        private readonly IUserDiet _userDiet;
        private readonly IUserAnswer _userAnswer;
        private readonly IDiet _diet;
        private readonly IQuestionOptionService _questionOption;
        private readonly ISendDiet _sendDiet;
        private readonly IFileListService _fileList;
        private readonly ILogger<UserDietController> _logger;
        public UserDietController(IQuestion question, IUserDiet userDiet, IUserAnswer userAnswer, IDiet diet, IQuestionOptionService questionOption, ISendDiet sendDiet, IFileListService fileList, ILogger<UserDietController> logger, IUser user, IDietProfileService profileService, IDietEntryUseCase dietEntry, IConfirmExpiredDietUseCase confirmExpiredDiet, ISubmitDietAnswersUseCase submitDietAnswers, IChooseDietRecipientUseCase chooseDietRecipient)
        {
            _question = question;
            _userDiet = userDiet;
            _userAnswer = userAnswer;
            _diet = diet;
            _questionOption = questionOption;
            _sendDiet = sendDiet;
            _fileList = fileList;
            _logger = logger;
            _User = user;
            _profileService = profileService;
            _dietEntry = dietEntry;
            _confirmExpiredDiet = confirmExpiredDiet;
            _submitDietAnswers = submitDietAnswers;
            _chooseDietRecipient = chooseDietRecipient;
        }
        public async Task<IActionResult> MyDiet()
        {

            var userId = User.GetUserId();
            var owner = await _User.GetUserByUserId(userId);
            if (owner == null)
                return Unauthorized();

            var selfProfile = await _profileService.EnsureSelfProfileAsync(owner);
            var profiles = await _profileService.GetProfilesAsync(userId);
            var activeId = HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId);
            var activeProfile = activeId.HasValue
                ? await _profileService.GetProfileAsync(userId, activeId.Value)
                : null;
            activeProfile ??= selfProfile;
            HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, activeProfile.Id);

            ViewBag.Profiles = profiles;
            ViewBag.ActiveProfileId = activeProfile.Id;
            ViewBag.ActiveProfileName = activeProfile.FullName;
            ViewBag.LegacyDiets = await _userDiet.GetLegacyDietsByUserId(userId);
            return View(await _userDiet.GetAllDietsByProfileId(userId, activeProfile.Id));
        }
     public async Task<IActionResult> showLastDiet(int DietId, int ParentId = 0, int? ProfileId = null)
        {
            if (DietId <= 0)
            {
                _logger.LogWarning("شناسه رژیم نامعتبر: {DietId}", DietId);

                return BadRequest("شناسه رژیم نامعتبر است.");
            }
            var diet = await _diet.GetDietById(DietId);
            if (diet == null)
            {
                _logger.LogWarning("رژیمی با شناسه {DietId} یافت نشد", DietId);
                return NotFound();
            }

            int? profileId = ProfileId;
            string recipientName = null;
            if (ParentId != 0)
            {
                var parentCheck = await _chooseDietRecipient.ValidateParentAsync(User.GetUserId(), DietId, ParentId, ProfileId);
                if (parentCheck.Outcome != ChooseDietRecipientOutcome.Valid)
                    return NotFound();
                var parent = parentCheck.Parent!;
                profileId = parent.ProfileId;
                recipientName = parent.Profile?.FullName;
                if (!profileId.HasValue)
                {
                    var parentAnswers = await _userAnswer.GetUserAnswerByUserIdAndUserDietId(parent.UserId, parent.Id);
                    recipientName = parentAnswers.FirstOrDefault(answer => answer.QuestionId == 1)?.Answer;
                }
            }
            else
            {
                var activeProfile = ProfileId.HasValue
                    ? await _profileService.GetProfileAsync(User.GetUserId(), ProfileId.Value)
                    : await GetActiveProfileAsync();
                if (activeProfile == null)
                    return ProfileId.HasValue ? BadRequest("پروفایل انتخاب‌شده معتبر نیست.") : RedirectToAction("Index", "DietProfile");
                profileId = activeProfile.Id;
                recipientName = activeProfile.FullName;
                if (!ProfileId.HasValue)
                    HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, activeProfile.Id);
            }

            var existingOrders = await _userDiet.GetAllDietsByUserIdAndDietId(
                User.GetUserId(), DietId, profileId, recipientName);
            if (!existingOrders.Any())
                return RedirectToAction("Index", new { DietId, ParentId, ProfileId = profileId });

            return View(existingOrders.OrderByDescending(order => order.CreateAt).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> ReviewExpiredDiet(int userDietId)
        {
            var review = await _confirmExpiredDiet.ReviewAsync(User.GetUserId(), userDietId);
            if (review.Outcome == ConfirmExpiredDietOutcome.NotFoundOrNotOwned)
                return NotFound();
            if (review.Outcome == ConfirmExpiredDietOutcome.NoLongerFillForm)
                return RedirectToAction("MyDiet");
            if (review.Outcome == ConfirmExpiredDietOutcome.StillWithinReviewWindow)
                return RedirectToAction("StartPayment", "UserPanel", new { UserDietId = userDietId });

            return View("ReviewExpiredDiet", review.Order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmExpiredDiet(int userDietId)
        {
            var userId = User.GetUserId();
            var result = await _confirmExpiredDiet.ExecuteAsync(userId, userDietId);

            switch (result.Outcome)
            {
                case ConfirmExpiredDietOutcome.NotFoundOrNotOwned:
                    return NotFound();
                case ConfirmExpiredDietOutcome.NoLongerFillForm:
                    return RedirectToAction("MyDiet");
                case ConfirmExpiredDietOutcome.StillWithinReviewWindow:
                    return RedirectToAction("StartPayment", "UserPanel", new { UserDietId = userDietId });
                case ConfirmExpiredDietOutcome.WeightQuestionMissing:
                    TempData[warning] = $"سؤال وزن با شناسه {result.WeightQuestionId} در فرم این رژیم پیدا نشد؛ برای جلوگیری از پاک‌شدن پاسخ اشتباه، فرم تغییر نکرد.";
                    return RedirectToAction("MyDiet");
                case ConfirmExpiredDietOutcome.Confirmed:
                    TempData["DietReviewRefillOrderId"] = userDietId;
                    TempData[warning] = "این فرم را حدود ۴۸ ساعت پیش تکمیل کرده‌اید. پاسخ‌های قبلی برای بررسی نمایش داده می‌شوند؛ لطفاً آن‌ها را بازبینی و وزن فعلی را وارد کنید.";
                    return RedirectToAction("Index", new
                    {
                        DietId = result.DietId,
                        ParentId = result.ParentId,
                        ProfileId = result.ProfileId
                    });
                default:
                    throw new InvalidOperationException($"Unhandled expired diet outcome: {result.Outcome}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ChooseRecipient(int DietId, int ParentId = 0)
        {
            if (DietId <= 0)
                return BadRequest("شناسه رژیم نامعتبر است.");

            var diet = await _diet.GetDietById(DietId);
            if (diet == null)
                return NotFound();

            var owner = await _User.GetUserByUserId(User.GetUserId());
            if (owner == null)
                return Unauthorized();
            var selfProfile = await _profileService.EnsureSelfProfileAsync(owner);
            var profiles = await _profileService.GetProfilesAsync(User.GetUserId());
            var activeProfileId = HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId);
            var model = new DietRecipientSelectionVm
            {
                DietId = DietId,
                DietName = diet.Name,
                ParentId = ParentId,
                Profiles = profiles,
                SelectedProfileId = activeProfileId.HasValue && profiles.Any(profile => profile.Id == activeProfileId.Value)
                    ? activeProfileId
                    : selfProfile.Id
            };

            if (ParentId != 0)
            {
                var parentCheck = await _chooseDietRecipient.ValidateParentAsync(User.GetUserId(), DietId, ParentId, null);
                if (parentCheck.Outcome != ChooseDietRecipientOutcome.Valid)
                    return NotFound();
                var parent = parentCheck.Parent!;

                if (!parent.ProfileId.HasValue)
                    return RedirectToAction("Index", new { DietId, ParentId });

                var profile = await _profileService.GetProfileAsync(User.GetUserId(), parent.ProfileId.Value);
                if (profile == null)
                    return NotFound();

                model.Profiles = new[] { profile };
                model.SelectedProfileId = profile.Id;
                model.IsFollowUp = true;
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChooseRecipient(int DietId, int ProfileId, int ParentId = 0)
        {
            var validation = await _chooseDietRecipient.ValidateAsync(User.GetUserId(), DietId, ProfileId, ParentId);
            if (validation == ChooseDietRecipientOutcome.DietNotFound)
                return NotFound();
            if (validation != ChooseDietRecipientOutcome.Valid)
                return NotFound();

            if (ParentId != 0)
            {
                return RedirectToAction("Index", new { DietId, ParentId, ProfileId });
            }

            return RedirectToAction("Index", new { DietId, ProfileId });
        }
        public async Task<IActionResult> Index(int DietId, int ParentId = 0, int? ProfileId = null)
        {
            _logger.LogInformation(EventIdList.Read,
           "نمایش فرم سوالات رژیم. DietId={DietId}, ParentId={ParentId}, UserId={UserId}",DietId, ParentId, User.GetUserId());

            if (DietId <= 0)
            {
                _logger.LogWarning("شناسه رژیم نامعتبر: {DietId}", DietId);

                return BadRequest("شناسه رژیم نامعتبر است.");
            }
        
            var diet = await _diet.GetDietById(DietId);
            if (diet == null)
            {
                _logger.LogWarning("رژیمی با شناسه {DietId} یافت نشد", DietId);
                return NotFound();
            }
            int? profileId;
            string? profileName = null;
            string? profileRelationship = null;
            if (ParentId != 0)
            {
                var parentCheck = await _chooseDietRecipient.ValidateParentAsync(User.GetUserId(), DietId, ParentId, ProfileId);
                if (parentCheck.Outcome != ChooseDietRecipientOutcome.Valid)
                    return NotFound();
                var parent = parentCheck.Parent!;
                profileId = parent.ProfileId;
                profileName = parent.Profile?.FullName;
                profileRelationship = parent.Profile?.Relationship;
            }
            else
            {
                var selected = ProfileId.HasValue
                    ? await _profileService.GetProfileAsync(User.GetUserId(), ProfileId.Value)
                    : await GetActiveProfileAsync();
                if (selected == null)
                    return BadRequest("پروفایل انتخاب‌شده معتبر نیست.");
                profileId = selected.Id;
                profileName = selected.FullName;
                profileRelationship = selected.Relationship;
                if (!ProfileId.HasValue)
                    HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, selected.Id);
            }

            var approvedOrderIdText = TempData.Peek("DietReviewRefillOrderId")?.ToString();
            var hasApprovedExpiredOrderId = int.TryParse(approvedOrderIdText, out var approvedExpiredOrderId);
            var entryDecision = await _dietEntry.ResolveAsync(
                User.GetUserId(), DietId, profileId, profileName, ParentId,
                hasApprovedExpiredOrderId ? approvedExpiredOrderId : null);
            if (entryDecision.Action == DietEntryAction.ShowLastDiet)
            {
                return RedirectToAction("showLastDiet", new { DietId, ProfileId = profileId });
            }
            if (entryDecision.Action == DietEntryAction.StartFollowUp)
                return RedirectToAction("Index", new { DietId, ParentId = entryDecision.ParentDietId, ProfileId = profileId });

            // The expired form is the source for the refreshed dynamic form. Keep its
            // answers so the user can review them, while the weight answer cleared by
            // ConfirmExpiredDiet stays empty. File controls cannot be prefilled by HTML.
            var previousAnswers = !entryDecision.ApprovedExpiredOrderId.HasValue
                ? new Dictionary<int, string>()
                : (await _userAnswer.GetUserAnswerByUserIdAndUserDietId(
                        User.GetUserId(), entryDecision.ApprovedExpiredOrderId.Value))
                    .Where(answer => !string.IsNullOrWhiteSpace(answer.Answer))
                    .GroupBy(answer => answer.QuestionId)
                    .ToDictionary(group => group.Key, group => group.First().Answer);
            TempData.Remove("DietReviewRefillOrderId");

            bool firstform = true;
            if (ParentId != 0)
            {
                firstform = false;
            }

           




            var HasDiet = entryDecision.HasExistingDiet;
            var obj = await _question.GetQuestionByDietIdAsync(DietId, firstform);


            var res = new List<DynamicQuestionVm>();
            foreach (var q in obj.OrderBy(a => a.Order))
            {
                var options = await _questionOption.GetByQuestionIdAsync(q.Id);
                res.Add(new DynamicQuestionVm
                {
                    QuestionId = q.Id,
                    QuestionText = q.Name,
                    FieldType = q.FieldType,
                    Order = q.Order,
                    IsRequired = q.IsRequired,
                    DietId = DietId,
                    Answer = previousAnswers.TryGetValue(q.Id, out var previousAnswer)
                        && q.FieldType != FieldType.file
                            ? previousAnswer
                            : "",
                    Options = options.Select(o => new SelectListItem
                    {
                        Value = o.OptionText,
                        Text = o.OptionText
                    }).ToList()
                });
            }
            var data = new ShowQuestionToUserVM()
            {
                DietId = DietId,
                DietName = diet.Name,
                parentId = ParentId,
                ProfileId = profileId,
                ProfileName = profileName,
                ProfileRelationship = profileRelationship,
                Questions = res
            };
            if (HasDiet && ParentId == 0)
            {
                //return RedirectToAction("showLastDiet", new { DietId = DietId });
                _logger.LogInformation("کاربر {UserId} قبلاً این رژیم را داشته است.", User.GetUserId());
                TempData["Double"] =
                    "شما قبلا این رژیم را تهیه نموده‌اید. در صورت درخواست تکرار، از پنل خود قسمت " +
                    "<a href='" + Url.Action("mydiet", "userDiet") + "'>رژیم‌های من</a> اقدام فرمائید در غیر اینصورت نام رژیم گیرنده را وارد نمایید .";
            }

            return View(data);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InsertAnswer(ShowQuestionToUserVM vm)
        {
            var userId = User.GetUserId();
            _logger.LogInformation("Submitting diet answers for UserId={UserId}, DietId={DietId}", userId, vm.DietId);
            try
            {
                var files = vm.Questions
                    .Where(question => question.Attachments != null)
                    .SelectMany(question => question.Attachments!)
                    .ToList();

                if (FileTools.GetAllSize(files) / 1024 / 1024 > 2)
                {
                    TempData["UploadError"] = "حجم فایل‌های آپلودی نمی‌تواند از 2 مگابایت بیشتر باشد.";
                    return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
                }

                if (!FileTools.IsValidUploadedFile(files))
                {
                    TempData["UploadError"] = "فرمت فایل‌های آپلودشده معتبر نیست.";
                    return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
                }

                var preparation = await _submitDietAnswers.PrepareAsync(vm, userId);
                if (preparation.Outcome == SubmitDietAnswersOutcome.ParentOrderNotFoundOrNotAllowed)
                    return NotFound();
                if (preparation.Outcome == SubmitDietAnswersOutcome.ProfileNotFoundOrNotOwned)
                    return BadRequest("پروفایل انتخاب‌شده معتبر نیست.");

                if (!ModelState.IsValid)
                {
                    var invalidFields = ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .Select(entry => new
                        {
                            Field = entry.Key,
                            Errors = entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray()
                        })
                        .ToArray();
                    _logger.LogWarning("Diet form validation failed for UserId={UserId}. Fields={@InvalidFields}", userId, invalidFields);
                    return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
                }

                var submission = await _submitDietAnswers.ExecuteAsync(vm, userId, preparation.RecipientName);
                if (submission.Outcome == SubmitDietAnswersOutcome.Failed || submission.UserDiet == null)
                {
                    _logger.LogError("Diet answer submission failed for UserId={UserId}, DietId={DietId}", userId, vm.DietId);
                    TempData[Error] = ErrorMessage;
                    return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
                }

                if (submission.IsDuplicate)
                {
                    _logger.LogInformation("Duplicate diet request rejected for UserId={UserId}, DietId={DietId}, UserDietId={UserDietId}", userId, vm.DietId, submission.UserDiet.Id);
                    TempData[warning] = "این درخواست قبلاً ثبت شده است؛ از بخش رژیم‌های من ادامه دهید.";
                    return RedirectToAction("MyDiet");
                }

                _logger.LogInformation("Diet answer submission succeeded for UserId={UserId}, DietId={DietId}", userId, vm.DietId);
                TempData[Success] = SuccessMessage;
                return RedirectToAction("StartPayment", "UserPanel", new { UserDietId = submission.UserDiet.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(EventIdList.Error, ex, "Diet answer submission failed for UserId={UserId}, DietId={DietId}", userId, vm.DietId);
                TempData[Error] = ErrorMessage;
                return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
            }
       
        }

   
        public async Task<IActionResult> GetDiet(int UserDietId)
        {
            var sendDiet = await _sendDiet.GetSendDietByUserDietIdAndUserId(UserDietId, User.GetUserId());
            if (sendDiet == null)
                return NotFound();

            ShowUserDietVm obj = new ShowUserDietVm()
            {
                SendDiet = sendDiet,
                fileLists = await _fileList.GetByUserDietAsync(UserDietId, false)
            };

            return View(obj);
        }
        private async Task<ShowQuestionToUserVM> make(ShowQuestionToUserVM vm, int ParentId, int? profileId = null)
        {
            bool firstform = true;
            if (ParentId != 0)
            {
                firstform = false;
            }
            var form = await _userDiet.UserHasDiet(User.GetUserId(), vm.DietId, profileId);
            var obj = await _question.GetQuestionByDietIdAsync(vm.DietId, firstform);


            var res = new List<DynamicQuestionVm>();
            foreach (var q in obj.OrderBy(a => a.Order))
            {
                var options = await _questionOption.GetByQuestionIdAsync(q.Id);
                res.Add(new DynamicQuestionVm
                {
                    QuestionId = q.Id,
                    QuestionText = q.Name,
                    FieldType = q.FieldType,
                    Order = q.Order,
                    IsRequired = q.IsRequired,
                    DietId = vm.DietId,
                    Answer = "",
                    Options = options.Select(o => new SelectListItem
                    {
                        Value = o.OptionText,
                        Text = o.OptionText
                    }).ToList()
                });
            }
            var data = new ShowQuestionToUserVM()
            {
                DietId = vm.DietId,
                DietName = vm.DietName,
                parentId = ParentId,
                ProfileId = profileId,
                ProfileName = profileId.HasValue
                    ? (await _profileService.GetProfileAsync(User.GetUserId(), profileId.Value))?.FullName
                    : vm.ProfileName,
                ProfileRelationship = profileId.HasValue
                    ? (await _profileService.GetProfileAsync(User.GetUserId(), profileId.Value))?.Relationship
                    : vm.ProfileRelationship,
                Questions = res
            };
            return data;
        }

        private async Task<Domain.User.DietProfile?> GetActiveProfileAsync()
        {
            var userId = User.GetUserId();
            var selectedId = HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId);
            if (selectedId.HasValue)
            {
                var selected = await _profileService.GetProfileAsync(userId, selectedId.Value);
                if (selected != null)
                    return selected;
            }

            var owner = await _User.GetUserByUserId(userId);
            if (owner == null)
                return null;

            var selfProfile = await _profileService.EnsureSelfProfileAsync(owner);
            HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, selfProfile.Id);
            return selfProfile;
        }

    }

}
