using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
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
        private readonly IUserDiet _userDiet;
        private readonly IQuestion _question;
        private readonly IUserAnswer _userAnswer;
        private readonly ISendDiet _sendDiet;
        private readonly IFileListService _fileList;
        private readonly ILogger<DietOrderController> _logger;
        private readonly ILogger _auditLogger;
        private readonly ISms _sms;
        private readonly IUser _user;
        public DietOrderController(IUserDiet userDiet, IQuestion question, IUserAnswer userAnswer, ISendDiet sendDiet, IFileListService fileList, ILogger<DietOrderController> logger, ILoggerFactory loggerFactory, ISms sms, IUser user)
        {
            _userDiet = userDiet;
            _question = question;
            _userAnswer = userAnswer;
            _sendDiet = sendDiet;
            _fileList = fileList;
            _logger = logger;
            _auditLogger = loggerFactory.CreateLogger("SecurityAudit.UserDataAccess");
            _sms = sms;
            _user = user;
        }

        public async Task<IActionResult> Index(int? userId, string fullName, string mobile, string paymentStatus = "all",int pageNumber = 1,int pageSize = 10)
        {
            
            
            
            _logger.LogInformation(EventIdList.Read, "Admin درخواست لیست همه سفارش‌ها");
            string paymentStatusFilter = paymentStatus;
            if (string.Equals(paymentStatus, "all", StringComparison.OrdinalIgnoreCase))
            {
                paymentStatusFilter = null;
            }

            var result = await _userDiet.GetAllDietsByFilter(
            userId,           // همون ورودی کاربر
            paymentStatusFilter,    // بعد از تبدیل "all" به null
            fullName,         // همون ورودی
            mobile,           // همون ورودی
            pageNumber,
            pageSize
        );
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
            var userDietList = (await _userDiet.GetAllParentAndChild(UserDietId) ?? Enumerable.Empty<UserDiet>())
                .Append(order)
                .GroupBy(diet => diet.Id)
                .Select(group => group.First())
                .OrderByDescending(diet => diet.CreateAt)
                .ToList();
            var userifno = await _userDiet.GetUserInfoByuserDietId(UserDietId);

            var weightPoints = new List<(DateTime Date, int Id, decimal Weight)>();
            foreach (var diet in userDietList)
            {
                var answers = await _userAnswer.GetUserAnswerByUserIdAndUserDietId(order.UserId, diet.Id);
                var weightAnswer = answers.FirstOrDefault(answer =>
                    !string.IsNullOrWhiteSpace(answer.QuestionText) && answer.QuestionText.Contains("وزن", StringComparison.OrdinalIgnoreCase));
                if (weightAnswer == null) continue;

                var normalizedWeight = weightAnswer.Answer?.Trim()
                    .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3').Replace('۴', '4')
                    .Replace('۵', '5').Replace('۶', '6').Replace('۷', '7').Replace('۸', '8').Replace('۹', '9')
                    .Replace('٫', '.').Replace(',', '.');
                if (decimal.TryParse(normalizedWeight, NumberStyles.Number, CultureInfo.InvariantCulture, out var weight) && weight > 0 && weight <= 500)
                    weightPoints.Add((diet.CreateAt, diet.Id, weight));
            }

            ShowUserFormVM obj = new ShowUserFormVM()
            {
                UserId = order.UserId,
                userDiets = userDietList,
                UserFile = await _fileList.GetByUserDietAsync(UserDietId, true),
                showUserAnswerVMs = await _userAnswer.GetUserAnswerByUserIdAndUserDietId(order.UserId, UserDietId),
                UserIfo= userifno,
                ProfileRelationship = order.Profile?.Relationship,
                CurrentForm = order,
                CurrentUserDietId = order.Id,
                WeightChartLabels = weightPoints.OrderBy(point => point.Date).ThenBy(point => point.Id)
                    .Select(point => point.Date.ToPersian() + " (" + point.Id + ")").ToList(),
                WeightChartValues = weightPoints.OrderBy(point => point.Date).ThenBy(point => point.Id)
                    .Select(point => point.Weight).ToList()
            };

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
            var send = await _sendDiet.GetSendDietByUserDietId(UserDietId);
            ViewBag.File = await _fileList.GetByUserDietAsync(UserDietId, false);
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
                return View(sendDiet);
            }
            Boolean result = false;
            var MyUser =await _userDiet.GetUserDietById(sendDiet.UserDietId);
            try
            {
                var old = await _sendDiet.GetSendDietByUserDietId(sendDiet.UserDietId);
                //first time
                if (old == null)
                {
                    result = await _sendDiet.InsertSendDiet(sendDiet);

                    _logger.LogInformation(EventIdList.InsertId, "رژیم جدید ارسال شد. UserDietId={UserDietId}", sendDiet.UserDietId);
                }
                //second time
                else
                {
                    old.Descript = sendDiet.Descript;
                    result = await _sendDiet.UpdateSendDiet(old);
                    _logger.LogInformation(EventIdList.UpdateId, "رژیم موجود بروزرسانی شد. UserDietId={UserDietId}", sendDiet.UserDietId);
                }
                //inser or update suceess
                if (result)
                {
                    await _userDiet.UpdateToSend(sendDiet.UserDietId);
                    await _sms.UserAlarm(MyUser.User.UserName,503720,MyUser.User.FullName);
                    TempData[Success] = SuccessMessage;
                    return RedirectToAction("Index");
                }
                else
                {
                    _logger.LogError(EventIdList.Error, "ثبت یا ویرایش رژیم ارسالی با شکست مواجه شد. UserDietId={UserDietId}", sendDiet.UserDietId);
                    TempData[Error] = ErrorMessage;
                    return View(sendDiet);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(EventIdList.Error, ex, "خطا در پردازش ارسال رژیم. UserDietId={UserDietId}", sendDiet.UserDietId);
                TempData[Error] = "خطایی در ثبت اطلاعات رخ داد.";
                return View(sendDiet);
            }

        }
        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile file, int UserDietId)
        {
            _logger.LogInformation(EventIdList.InsertId, "بارگذاری فایل برای UserDietId={UserDietId} و فایل با آدرس file={file}", UserDietId,file.Name);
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



            var fileName = FileTools.GetFileName(file);

            var FileResult = FileTools.UploadFile(file, fileName, "Attachment");
            if (!FileResult.Success)
            {
                _logger.LogError(EventIdList.Error, "بارگذاری فایل {FileName} با مشکل مواجه شد. UserDietId={UserDietId}", fileName, UserDietId);
                ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                return Json(new { fileName });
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

                var fileResult = FileTools.DeleteFile("/FileUpload/Attachment/" + fileName);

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
