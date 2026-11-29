using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Dr;
using Application.Users;
using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebStore.Base;

namespace DrMoradi.Areas.UserPanel.Controllers
{
    [Area(AreaName.UserPanel)]
    [Authorize]
    public class UserDietController : BaseController
    {
        private readonly IDietProfileService _profileService;
        private readonly IGetDietProfilePageQuery _dietProfilePage;
        private readonly IGetDietRecipientSelectionPageQuery _dietRecipientSelectionPage;
        private readonly IGetDietEntryFormUseCase _dietEntryForm;
        private readonly IDietFormQuery _dietFormQuery;
        private readonly IShowLastDietQuery _showLastDietQuery;
        private readonly IConfirmExpiredDietUseCase _confirmExpiredDiet;
        private readonly ISubmitDietAnswersUseCase _submitDietAnswers;
        private readonly IChooseDietRecipientUseCase _chooseDietRecipient;
        private readonly IGetUserDietOverviewQuery _dietOverview;
        private readonly IUserDiet _userDiet;
        private readonly ISendDiet _sendDiet;
        private readonly IFileListService _fileList;
        private readonly ILogger<UserDietController> _logger;
        public UserDietController(IUserDiet userDiet, ISendDiet sendDiet, IFileListService fileList, ILogger<UserDietController> logger, IDietProfileService profileService, IGetDietProfilePageQuery dietProfilePage, IGetDietRecipientSelectionPageQuery dietRecipientSelectionPage, IGetDietEntryFormUseCase dietEntryForm, IDietFormQuery dietFormQuery, IShowLastDietQuery showLastDietQuery, IConfirmExpiredDietUseCase confirmExpiredDiet, ISubmitDietAnswersUseCase submitDietAnswers, IChooseDietRecipientUseCase chooseDietRecipient, IGetUserDietOverviewQuery dietOverview)
        {
            _userDiet = userDiet;
            _sendDiet = sendDiet;
            _fileList = fileList;
            _logger = logger;
            _profileService = profileService;
            _dietProfilePage = dietProfilePage;
            _dietRecipientSelectionPage = dietRecipientSelectionPage;
            _dietEntryForm = dietEntryForm;
            _dietFormQuery = dietFormQuery;
            _showLastDietQuery = showLastDietQuery;
            _confirmExpiredDiet = confirmExpiredDiet;
            _submitDietAnswers = submitDietAnswers;
            _chooseDietRecipient = chooseDietRecipient;
            _dietOverview = dietOverview;
        }
        public async Task<IActionResult> MyDiet()
        {

            var userId = User.GetUserId();
            var overview = await _dietOverview.Execute(userId, HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId));
            if (overview == null)
                return Unauthorized();

            var profiles = overview.Profiles;
            var activeProfile = overview.ActiveProfile;
            HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, activeProfile.Id);

            ViewBag.Profiles = profiles;
            ViewBag.ActiveProfileId = activeProfile.Id;
            ViewBag.ActiveProfileName = activeProfile.FullName;
            ViewBag.LegacyDiets = overview.LegacyDiets;
            return View(overview.Diets);
        }
     public async Task<IActionResult> showLastDiet(int DietId, int ParentId = 0, int? ProfileId = null)
        {
            if (DietId <= 0)
            {
                _logger.LogWarning("شناسه رژیم نامعتبر: {DietId}", DietId);

                return BadRequest("شناسه رژیم نامعتبر است.");
            }
            var resolution = await _chooseDietRecipient.ResolveAsync(
                User.GetUserId(), DietId, ParentId, ProfileId,
                HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId));
            var diet = resolution.Diet;
            if (diet == null)
            {
                _logger.LogWarning("رژیمی با شناسه {DietId} یافت نشد", DietId);
                return NotFound();
            }

            int? profileId = ProfileId;
            string recipientName = null;
            if (ParentId != 0)
            {
                if (resolution.Outcome != ChooseDietRecipientOutcome.Valid)
                    return NotFound();
                var parent = resolution.Parent!;
                profileId = parent.ProfileId;
                recipientName = resolution.Profile?.FullName;
                if (!profileId.HasValue)
                {
                    recipientName = await _dietFormQuery.GetLegacyRecipientNameAsync(parent.UserId, parent.Id);
                }
            }
            else
            {
                var activeProfile = resolution.Outcome == ChooseDietRecipientOutcome.Valid ? resolution.Profile : null;
                if (activeProfile == null)
                    return ProfileId.HasValue ? BadRequest("پروفایل انتخاب‌شده معتبر نیست.") : RedirectToAction("Index", "DietProfile");
                profileId = activeProfile.Id;
                recipientName = activeProfile.FullName;
                if (!ProfileId.HasValue)
                    HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, activeProfile.Id);
            }

            var existingOrders = await _showLastDietQuery.GetOrdersAsync(
                User.GetUserId(), DietId, profileId, recipientName);
            if (existingOrders.Count == 0)
                return RedirectToAction("Index", new { DietId, ParentId, ProfileId = profileId });

            return View(existingOrders);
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
            var result = await _dietRecipientSelectionPage.ExecuteAsync(
                User.GetUserId(), DietId, ParentId,
                HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId));

            return result.Outcome switch
            {
                DietRecipientSelectionPageOutcome.InvalidDietId => BadRequest("شناسه رژیم نامعتبر است."),
                DietRecipientSelectionPageOutcome.DietNotFound => NotFound(),
                DietRecipientSelectionPageOutcome.ProfilesNotFound => Unauthorized(),
                DietRecipientSelectionPageOutcome.ParentNotAllowed => NotFound(),
                DietRecipientSelectionPageOutcome.ParentWithoutProfile => RedirectToAction("Index", new { DietId, ParentId }),
                DietRecipientSelectionPageOutcome.Ready => View(result.Model),
                _ => throw new InvalidOperationException($"Unhandled recipient page outcome: {result.Outcome}")
            };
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
        
            var resolution = await _chooseDietRecipient.ResolveAsync(
                User.GetUserId(), DietId, ParentId, ProfileId,
                HttpContext.Session.GetInt32(DietProfileSession.ActiveProfileId));
            var diet = resolution.Diet;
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
                if (resolution.Outcome != ChooseDietRecipientOutcome.Valid)
                    return NotFound();
                var parent = resolution.Parent!;
                profileId = parent.ProfileId;
                profileName = resolution.Profile?.FullName;
                profileRelationship = resolution.Profile?.Relationship;
            }
            else
            {
                var selected = resolution.Outcome == ChooseDietRecipientOutcome.Valid ? resolution.Profile : null;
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
            var entryForm = await _dietEntryForm.ExecuteAsync(
                User.GetUserId(), DietId, diet.Name, ParentId, profileId, profileName, profileRelationship,
                hasApprovedExpiredOrderId ? approvedExpiredOrderId : null);
            var entryDecision = entryForm.Decision;
            if (entryDecision.Action == DietEntryAction.ShowLastDiet)
            {
                return RedirectToAction("showLastDiet", new { DietId, ProfileId = profileId });
            }
            if (entryDecision.Action == DietEntryAction.StartFollowUp)
                return RedirectToAction("Index", new { DietId, ParentId = entryDecision.ParentDietId, ProfileId = profileId });

            // The expired form is the source for the refreshed dynamic form. Keep its
            // answers so the user can review them, while the weight answer cleared by
            // ConfirmExpiredDiet stays empty. File controls cannot be prefilled by HTML.
            TempData.Remove("DietReviewRefillOrderId");
            var HasDiet = entryDecision.HasExistingDiet;
            var data = entryForm.Form!;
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
                var uploadValidation = _submitDietAnswers.ValidateUploads(vm);

                if (uploadValidation == DietAnswerUploadValidation.TooLarge)
                {
                    TempData["UploadError"] = "حجم فایل‌های آپلودی نمی‌تواند از 2 مگابایت بیشتر باشد.";
                    return View("Index", await make(vm, vm.parentId.GetValueOrDefault(), vm.ProfileId));
                }

                if (uploadValidation == DietAnswerUploadValidation.InvalidFile)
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
                    var invalidFields = new List<object>();
                    foreach (var entry in ModelState)
                    {
                        if (entry.Value?.Errors.Count > 0)
                        {
                            var errors = new string[entry.Value.Errors.Count];
                            for (var index = 0; index < entry.Value.Errors.Count; index++)
                                errors[index] = entry.Value.Errors[index].ErrorMessage;
                            invalidFields.Add(new { Field = entry.Key, Errors = errors });
                        }
                    }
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
            return await _dietFormQuery.BuildAsync(User.GetUserId(), vm.DietId, vm.DietName, ParentId,
                profileId, vm.ProfileName, vm.ProfileRelationship);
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

            var profilePage = await _dietProfilePage.Execute(userId);
            if (profilePage == null)
                return null;

            var selfProfile = profilePage.SelfProfile;
            HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, selfProfile.Id);
            return selfProfile;
        }

    }

}
