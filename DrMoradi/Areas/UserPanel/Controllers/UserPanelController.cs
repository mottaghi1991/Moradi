using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Enums;
using Application.Legacy.Extensions;
using Application.Sms;
using Application.Dr;
using Application.MainPage;
using Application.Payment;
using Application.Users;
using Domain;
using Domain.Payment;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using WebStore.Base;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace WebStore.Areas.UserPanel.Controllers
{
    [Area("UserPanel")]
    [Authorize]
    //[AllowAnonymous]
    public class UserPanelController : BaseController
    {
        private readonly IPayment _payment;
        private readonly IUserDiet _userDiet;
        private readonly IUser _user;
        private readonly IComment _Comment;
        private readonly ILogger<UserPanelController> _logger;
        private readonly ISms _sms;

        public UserPanelController(IPayment payment, IUserDiet userDiet, IUser user, ILogger<UserPanelController> logger, IComment comment, ISms sms)
        {
            _payment = payment;
            _userDiet = userDiet;
            _user = user;
            _logger = logger;
            _Comment = comment;
            _sms = sms;
        }

        [Route("/UserPanel")]
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("ورود کاربر {UserId} به UserPanel.Index", User.GetUserId());
            return RedirectToAction("Choose", "DietProfile");
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword()
        {
            var account = await _user.GetUserByUserId(User.GetUserId());
            if (account == null || account.IsAdmin)
                return Forbid();

            ViewBag.HasPhonePassword = _user.HasPhonePassword(account);
            return View(new ChangePhonePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePhonePasswordViewModel model)
        {
            var account = await _user.GetUserByUserId(User.GetUserId());
            if (account == null || account.IsAdmin)
                return Forbid();

            ViewBag.HasPhonePassword = _user.HasPhonePassword(account);
            if (!ViewBag.HasPhonePassword)
            {
                ModelState.AddModelError(string.Empty, "برای این حساب هنوز رمزی ثبت نشده است. ابتدا از حساب خارج شوید و با پیامک وارد شوید تا رمز عبور بسازید.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var changed = await _user.ChangePhonePasswordAsync(User.GetUserId(), model.CurrentPassword, model.NewPassword);
            if (!changed)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "رمز فعلی صحیح نیست.");
                return View(model);
            }

            TempData[Success] = "رمز عبور شما با موفقیت تغییر کرد.";
            return RedirectToAction(nameof(ChangePassword));
        }

        [HttpGet]
        public async Task<IActionResult> StartPayment(int UserDietId)
        {
            _logger.LogInformation("شروع فرایند پرداخت برای UserDietId={UserDietId}, UserId={UserId}", UserDietId, User.GetUserId());
            var userdiet = await _userDiet.GetUserDietById(UserDietId);
            if (userdiet == null || userdiet.UserId != User.GetUserId())
            {
                _logger.LogError("UserDiet با شناسه {UserDietId} یافت نشد. UserId={UserId}", UserDietId, User.GetUserId());
                TempData[Error] = "اطلاعات رژیم پیدا نشد";
                return RedirectToAction("Index");
            }

            if (userdiet.Status != UserDietstatus.FillForm)
                return RedirectToAction("MyDiet", "UserDiet");
            if (userdiet.CreateAt <= DateTime.UtcNow.AddHours(-48))
                return RedirectToAction("ReviewExpiredDiet", "UserDiet", new { userDietId = UserDietId });

            return View("PaymentStart", UserDietId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePayment(int UserDietId)
        {
            var userdiet = await _userDiet.GetUserDietById(UserDietId);
            if (userdiet == null || userdiet.UserId != User.GetUserId())
            {
                _logger.LogError("UserDiet با شناسه {UserDietId} یافت نشد. UserId={UserId}", UserDietId, User.GetUserId());
                TempData[Error] = "اطلاعات رژیم پیدا نشد";
                return RedirectToAction("Index");
            }

            if (userdiet.Status != UserDietstatus.FillForm)
                return RedirectToAction("MyDiet", "UserDiet");
            if (userdiet.CreateAt <= DateTime.UtcNow.AddHours(-48))
                return RedirectToAction("ReviewExpiredDiet", "UserDiet", new { userDietId = UserDietId });

            string callbackUrl = "https://drmoradi-diet.com/UserPanel/UserPanel/verify";
            var referrer = "https://drmoradi-diet.com/";
            var incomingReferrer = Request.Headers["Referer"].ToString();
            if (System.Uri.TryCreate(incomingReferrer, UriKind.Absolute, out var referrerUri) &&
                referrerUri.Scheme == Uri.UriSchemeHttps &&
                string.Equals(referrerUri.Host, "drmoradi-diet.com", StringComparison.OrdinalIgnoreCase))
            {
                referrer = referrerUri.GetLeftPart(UriPartial.Authority) + "/";
            }

            var First = await _payment.FirstRequestPayment(UserDietId, (int)userdiet.Amount, callbackUrl, userdiet.diet.Name, "", User.Identity?.Name, Application.Legacy.Enums.StoreType.Diet, false, referrer);
            if (First.data != null)
            {
                _logger.LogInformation("درخواست اولیه پرداخت موفق. Authority={Authority}, Amount={Amount}, UserId={UserId}", First.data.authority, userdiet.Amount, User.GetUserId());
                return RedirectToAction("SendTOBank", new { Url = "https://www.zarinpal.com/pg/StartPay/" + First.data.authority });
                //return RedirectToAction("SendTOBank", new { Url = "https://sandbox.zarinpal.com/pg/StartPay/" + First.data.authority });
            }
            else
            {
                _logger.LogError("درخواست اولیه پرداخت ناموفق. UserDietId={UserDietId}, UserId={UserId}", UserDietId, User.GetUserId());
                TempData[Error] = "صفحه پرداخت با مشکل مواجه گردیده است";
                return RedirectToAction("Index");
            }
        }
        public IActionResult SendTOBank(string Url)
        {
            _logger.LogInformation("انتقال کاربر {UserId} به درگاه بانکی. URL={Url}", User.GetUserId(), Url);
            return Redirect(Url);
        }
        [HttpGet]
        public async Task<IActionResult> verify(string Authority, string Status)
        {
            _logger.LogInformation("بازگشت از درگاه بانکی. Authority={Authority}, Status={Status}, UserId={UserId}", Authority, Status, User.GetUserId());
            if (Status == "OK")
            {
                var userdiet = await _userDiet.GetUserDietByAuthority(Authority);
                if (userdiet == null)
                {
                    _logger.LogError("هیچ UserDiet مرتبط با Authority={Authority} پیدا نشد. UserId={UserId}", Authority, User.GetUserId());
                    TempData[Error] = "پرداخت پیدا نشد";
                    return RedirectToAction("Index");
                }
                var payevent = await _payment.VerifyPayment(authority: Authority, (int)userdiet.Amount,StoreType.Diet,false);
                var myuser =await _user.GetUserByUserId(User.GetUserId());
                if (payevent.Error==null)
                {
                    _logger.LogInformation("پرداخت موفق. UserId={UserId}, Amount={Amount}, userdiet={userdiet}, Authority={Authority}",
                 User.GetUserId(), userdiet.Amount, userdiet, Authority);
                   await _sms.PaymentSucess(myuser.UserName, 502848, payevent.data.ref_id);
                    await _sms.AdminAlarm("09128390869", 502847, userdiet.Id.ToString(), myuser.FullName);
                    TempData[Success] = " درخواست رژیم شما در سایت دکتر معصومه مرادی ثبت شد و حداکثر تا ۴۸ ساعت کاری آینده رژیم برای شما ارسال می گردد شناسه پرداخت :"+ payevent.data.ref_id;
                    // نمایش خطا
                    return RedirectToAction("Index", "UserPanel", "UserPanel");
                }
                else
                {


                    _logger.LogWarning("پرداخت تایید نشد. UserId={UserId}, Amount={Amount}, Authority={Authority}",
                    User.GetUserId(), userdiet.Amount, Authority);
                    TempData[Error] = " پرداخت با مشکل مواجه گردیده است";
                    // نمایش خطا
                    return RedirectToAction("Index", "UserPanel", "UserPanel");
                }
            }
            if (Status == "NOK")
            {
                _logger.LogWarning("پرداخت لغو شد یا ناموفق بود. UserId={UserId}, Authority={Authority}",
          User.GetUserId(), Authority);
                TempData[Error] = " پرداخت با مشکل مواجه گردیده است";
                // نمایش خطا
                return RedirectToAction("Index", "UserPanel", "UserPanel");
            }

            _logger.LogWarning("وضعیت پرداخت موفق. Status={Status}, UserId={UserId}, Authority={Authority}",
           Status, User.GetUserId(), Authority);
            TempData[Success] = " از پرداخت شما متشکریم";
            // نمایش خطا
            return RedirectToAction("Index", "UserPanel", "UserPanel");
        }
        [HttpGet]
        public IActionResult FillForm()
        {
            _logger.LogInformation("ورود کاربر {UserId} به فرم تکمیل اطلاعات کاربری", User.GetUserId());
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FillForm(FillFromVm formVm)
        {
            _logger.LogInformation("ثبت فرم اطلاعات کاربر. UserId={UserId}, FullName={FullName}", User.GetUserId(), formVm.FullName);
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("مدل فرم معتبر نیست. UserId={UserId}", User.GetUserId());
                return View(formVm);
            }
            var obj = await _user.GetUserByUserId(User.GetUserId());
            obj.FullName = formVm.FullName;
            obj.City = formVm.City;
            obj.gender = formVm.gender;
            obj.Job = formVm.Job;
            var result = await _user.UpdateAsync(obj);

            var claims = User.Claims.ToList();
            claims.RemoveAll(c => c.Type == ClaimTypes.Name);
            claims.Add(new Claim(ClaimTypes.Name, result.FullName));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
            _logger.LogInformation("اطلاعات کاربر {UserId} با موفقیت بروزرسانی شد. FullName={FullName}", User.GetUserId(), result.FullName);
            return RedirectToAction("Index");
        }
      
        public async Task<IActionResult> Comment()
        {
      
            return View(await _Comment.GetCommentsByUserId(User.GetUserId()));
        }
        public async Task<IActionResult> ReplayDetail(int CommentId)
        {
            if (CommentId <= 0)
                return NotFound();
            var obj = await _Comment.GetCommentbyid(CommentId);
            if (obj == null)
                return NotFound();
            var replay = await _Comment.GetRepolaybyid(CommentId);
            
            return View(new ShowCommentVm()
            {
                Id = CommentId,
                IsApproved = obj.IsApproved,
                CreateDate = obj.CreateDate.ToPersian(),
                EntityType = obj.EntityType,
                Mobile = obj.myUser?.UserName ?? obj.Mobile,
                UserComment = obj.Text,
                AdminComment = replay != null ? replay.Text : "",
                DietId = obj.EntityId ?? 0
            });
        }
    }
      

    }
