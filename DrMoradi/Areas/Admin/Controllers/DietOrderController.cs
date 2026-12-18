using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Files;
using Application.Sms;
using Application.Dr;
using Application.Dr;
using Application.Users;
using Domain;
using Domain.Dr;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Globalization;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers
{
    [Area(areaName: AreaName.Admin)]
    public class DietOrderController : BaseController
    {
        private readonly IUserDietService _userDiet;
        private readonly IQuestionService _question;
        private readonly IUserAnswerService _userAnswer;
        private readonly ISendDietService _sendDiet;
        private readonly IFileListService _fileList;
        private readonly ILogger<DietOrderController> _logger;
        private readonly ILogger _auditLogger;
        private readonly IUserService _user;
        private readonly IDietManagementUseCase _dietManagement;
        private readonly IFileStorage _fileStorage;
        public DietOrderController(IUserDietService userDiet, IQuestionService question, IUserAnswerService userAnswer, ISendDietService sendDiet, IFileListService fileList, ILogger<DietOrderController> logger, ILoggerFactory loggerFactory, IUserService user, IDietManagementUseCase dietManagement, IFileStorage fileStorage)
        {
            _userDiet = userDiet;
            _question = question;
            _userAnswer = userAnswer;
            _sendDiet = sendDiet;
            _fileList = fileList;
            _logger = logger;
            _auditLogger = loggerFactory.CreateLogger("SecurityAudit.UserDataAccess");
            _user = user;
            _dietManagement = dietManagement;
            _fileStorage = fileStorage;
        }

        public async Task<IActionResult> Index(int? userId, string fullName, string mobile, string paymentStatus = "Pay",int pageNumber = 1,int pageSize = 10)
        {
            if (string.IsNullOrWhiteSpace(paymentStatus))
                paymentStatus = "Pay";
            else if (string.Equals(paymentStatus, "all", StringComparison.OrdinalIgnoreCase))
                paymentStatus = "all";
            else if (Enum.TryParse<UserDietstatus>(paymentStatus, true, out var parsedStatus) &&
                     Enum.IsDefined(typeof(UserDietstatus), parsedStatus))
                paymentStatus = parsedStatus.ToString();
            else
                paymentStatus = "Pay";
            
            
            
            _logger.LogInformation(EventIdList.Read, "Admin درخواست لیست همه سفارش‌ها");
            var result = await _userDiet.GetAllDietsByFilter(
                userId,
                paymentStatus,
                fullName,
                mobile,
                pageNumber,
                pageSize);
            result.paymentStatus = paymentStatus;
            return View(result);
        }



        public async Task<IActionResult> UserForm(int UserDietId)
        {
            _logger.LogInformation(EventIdList.Read, "نمایش فرم کاربر برای UserDietId={UserDietId}", UserDietId);
            var order = await _userDiet.GetUserDietById(UserDietId);
            if (order == null)
            {
                _logger.LogWarning(EventIdList.NotFound, "هیچ رژیمی با UserDietId={UserDietId} پیدا نشد", UserDietId);
                return NotFound();

            }
            _auditLogger.LogInformation(EventIdList.Read,
                "Admin {AdminUserId} viewed diet form for user {TargetUserId}; UserDietId={UserDietId}",
                User.GetUserId(), order.UserId, UserDietId);
            var obj = await _dietManagement.BuildAsync(order);

            _logger.LogInformation(EventIdList.Read, "فرم کاربر {UserId} برای رژیم {UserDietId} آماده نمایش است", order.UserId, UserDietId);
            return View(obj);
        }

        public async Task<IActionResult> LoadUserFormDetails(int UserDietId)
        {
            _logger.LogInformation(EventIdList.Read, "نمایش جزئیات فرم برای UserDietId={UserDietId}", UserDietId);

            var order = await _userDiet.GetUserDietById(UserDietId);
            if (order == null)
                return NotFound();

            _auditLogger.LogInformation(EventIdList.Read,
                "Admin {AdminUserId} viewed diet form details for user {TargetUserId}; UserDietId={UserDietId}",
                User.GetUserId(), order.UserId, UserDietId);
            var userInfo = await _userDiet.GetUserInfoByuserDietId(UserDietId);

            var obj = new ShowUserFormVM()
            {
                UserFile = await _fileList.GetByUserDietAsync(UserDietId, true),
                showUserAnswerVMs = await _userAnswer.GetUserAnswerByUserIdAndUserDietId(order.UserId, UserDietId),
                UserIfo = userInfo,
                ProfileRelationship = order.Profile?.Relationship,
                CurrentForm = order,
                CurrentUserDietId = order.Id
            };

            return PartialView("_UserFormDetails", obj);
        }

        [HttpGet]
        public async Task<IActionResult> SendDiet(int UserDietId)
        {
            _logger.LogInformation(EventIdList.Read, "درخواست ارسال رژیم برای UserDietId={UserDietId}", UserDietId);
            if (UserDietId <= 0)
            {
                _logger.LogWarning(EventIdList.NotFound, "شناسه رژیم نامعتبر است: {UserDietId}", UserDietId);
                return BadRequest("شناسه رژیم نامعتبر است.");

            }
            var order = await LoadSendDietPageData(UserDietId);
            if (order == null)
                return NotFound();
            var send = await _sendDiet.GetSendDietByUserDietId(UserDietId);
            return View(new SendDiet()
            {
                UserDietId = UserDietId,
                Descript = send != null ? send.Descript : ""
            });
        }
        [HttpPost]
        public async Task<IActionResult> SendDiet(SendDiet sendDiet)
        {
            _logger.LogInformation(EventIdList.InsertId, "ثبت یا ویرایش رژیم ارسالی برای UserDietId={UserDietId}", sendDiet.UserDietId);
            if (!ModelState.IsValid)
            {
                _logger.LogWarning(EventIdList.Error, "مدل ارسالی برای رژیم نامعتبر است. UserDietId={UserDietId}", sendDiet.UserDietId);
                if (await LoadSendDietPageData(sendDiet.UserDietId) == null)
                    return NotFound();
                return View(sendDiet);
            }
            try
            {
                var result = await _sendDiet.SendToUserAsync(sendDiet);
                if (result.Outcome == SendDietToUserOutcome.Sent)
                {
                    _logger.LogInformation(EventIdList.UpdateId, "رژیم برای کاربر ارسال شد. UserDietId={UserDietId}", sendDiet.UserDietId);
                    TempData[Success] = SuccessMessage;
                    return RedirectToAction("Index");
                }
                if (result.Outcome == SendDietToUserOutcome.UserDietNotFound)
                    return NotFound();

                if (result.Outcome == SendDietToUserOutcome.SaveFailed)
                {
                    _logger.LogError(EventIdList.Error, "ثبت یا ارسال رژیم با شکست مواجه شد. UserDietId={UserDietId}", sendDiet.UserDietId);
                    TempData[Error] = ErrorMessage;
                    if (await LoadSendDietPageData(sendDiet.UserDietId) == null)
                        return NotFound();
                    return View(sendDiet);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(EventIdList.Error, ex, "خطا در پردازش ارسال رژیم. UserDietId={UserDietId}", sendDiet.UserDietId);
                TempData[Error] = "خطایی در ثبت اطلاعات رخ داد.";
                if (await LoadSendDietPageData(sendDiet.UserDietId) == null)
                    return NotFound();
                return View(sendDiet);
            }

            if (await LoadSendDietPageData(sendDiet.UserDietId) == null)
                return NotFound();
            return View(sendDiet);

        }

        private async Task<UserDiet?> LoadSendDietPageData(int userDietId)
        {
            var order = await _userDiet.GetUserDietById(userDietId);
            if (order == null)
                return null;

            ViewBag.UserForm = await _dietManagement.BuildAsync(order);
            ViewBag.File = await _fileList.GetByUserDietAsync(userDietId, false);
            return order;
        }
        [HttpPost]
        public async Task<IActionResult> Upload(IUploadedFile file, int UserDietId)
        {
            _logger.LogInformation(EventIdList.InsertId, "بارگذاری فایل برای UserDietId={UserDietId} و فایل با آدرس file={file}", UserDietId,file?.FileName);
            if (UserDietId <= 0)
            {
                _logger.LogWarning(EventIdList.Error, "شناسه رژیم نامعتبر برای آپلود فایل: {UserDietId}", UserDietId);
                return BadRequest("شناسه رژیم نامعتبر است.");

            }
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning(EventIdList.Error, "هیچ فایلی برای UserDietId={UserDietId} آپلود نشد", UserDietId);
                return BadRequest("هیچ فایلی ارسال نشده است.");

            }



            if (file.Length > 3L * 1024 * 1024)
                return BadRequest("حجم فایل نباید بیشتر از ۳ مگابایت باشد.");
            if (!FileTools.IsValidUploadedFile(new List<IUploadedFile> { file }, allowMp3: true))
                return BadRequest("فرمت فایل مجاز نیست؛ فقط JPG، PNG، PDF و MP3 پذیرفته می‌شود.");

            var fileName = _fileStorage.GetFileName(file);

            var FileResult = _fileStorage.UploadFile(file, fileName, "Attachment");
            if (!FileResult.Success)
            {
                _logger.LogError(EventIdList.Error, "بارگذاری فایل {FileName} با مشکل مواجه شد. UserDietId={UserDietId}", fileName, UserDietId);
                ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                return BadRequest("بارگذاری فایل با مشکل مواجه شد.");
            }
            var filePath = FileResult.FilePath;
            await _fileList.AddAsync(new FileList()
            {
                File = filePath,
                UserDietId = UserDietId,
                UserFile = false,

            });
            _logger.LogInformation(EventIdList.InsertId, "فایل {FileName} با موفقیت بارگذاری و ذخیره شد. UserDietId={UserDietId}", fileName, UserDietId);
            // نام فایل را برمی‌گردانیم
            return Json(new { fileName });


        }

        [HttpPost]
        public async Task<IActionResult> Delete(string fileName)
        {
            _logger.LogInformation(EventIdList.DeleteId, "درخواست حذف فایل دریافت شد FileName={FileName}", fileName);

            try
            {
                bool dbDeleted = await _fileList.DeleteByPathAsync("/FileUpload/Attachment/" + fileName);
                if (!dbDeleted)
                {
                    var vm = new FileUploadResult
                    {
                        Success = false,
                        ErrorMessage = "حذف از دیتابیس انجام نشد"
                    };
                    ModelState.AddModelError("", vm.ErrorMessage);
                    return StatusCode(StatusCodes.Status500InternalServerError, vm);
                }

                var fileResult = _fileStorage.DeleteFile("/FileUpload/Attachment/" + fileName);

                if (!fileResult.Success)
                {
                    ModelState.AddModelError("", fileResult.ErrorMessage);
                    return StatusCode(StatusCodes.Status500InternalServerError, fileResult);
                }

                return Json(fileResult);
            }
            catch (Exception ex)
            {
                var vm = new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = "خطای غیرمنتظره در حذف فایل"
                };
                _logger.LogError(EventIdList.Error, "(Controller.) خطا در حذف فایل {FileName}. Msg={Message}", fileName, ex.Message);
                ModelState.AddModelError("", vm.ErrorMessage);

                return StatusCode(StatusCodes.Status500InternalServerError, vm);
            }
        }

        [HttpGet]
        public async Task<IActionResult> UserInfo(int UserId)
        {
           var user=await _user.GetUserByUserId(UserId);
            if(user==null)
            {
                return NotFound();
            }
            return View(new FillFromVm()
            {
                City=user.City,
                FullName=user.FullName, 
                gender=user.gender,
                Job = user.Job
            });

        }

    }
}
