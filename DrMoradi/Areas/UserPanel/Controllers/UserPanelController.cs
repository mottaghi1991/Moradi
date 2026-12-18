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
        private readonly IUserService _user;
        private readonly ICommentService _Comment;
        private readonly ILogger<UserPanelController> _logger;
        private readonly IDietPaymentUseCase _dietPayment;

        public UserPanelController(IUserService user, ILogger<UserPanelController> logger, ICommentService comment, IDietPaymentUseCase dietPayment)
        {
            _user = user;
            _logger = logger;
            _Comment = comment;
            _dietPayment = dietPayment;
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
            _logger.LogInformation("Starting diet payment. UserDietId={UserDietId}, UserId={UserId}", UserDietId, User.GetUserId());
            var result = await _dietPayment.StartAsync(UserDietId, User.GetUserId());
            switch (result.Outcome)
            {
                case DietPaymentStartOutcome.NotFoundOrNotOwned:
                    TempData[Error] = "اطلاعات رژیم پیدا نشد";
                    return RedirectToAction("Index");
                case DietPaymentStartOutcome.NotPayable:
                    return RedirectToAction("MyDiet", "UserDiet");
                case DietPaymentStartOutcome.Expired:
                    return RedirectToAction("ReviewExpiredDiet", "UserDiet", new { userDietId = UserDietId });
                default:
                    var gateways = await _dietPayment.GetAvailableGatewaysAsync();
                    if (gateways.Count == 0)
                    {
                        TempData[Error] = "در حال حاضر هیچ درگاه پرداختی فعال نیست.";
                        return RedirectToAction("MyDiet", "UserDiet");
                    }
                    return View("PaymentStart", new PaymentSelectionPage(UserDietId, gateways));
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePayment(int UserDietId, string gateway)
        {
            var incomingReferrer = Request.Headers["Referer"].ToString();
            var referrer = "https://drmoradi-diet.com/";
            if (Uri.TryCreate(incomingReferrer, UriKind.Absolute, out var referrerUri) &&
                referrerUri.Scheme == Uri.UriSchemeHttps &&
                string.Equals(referrerUri.Host, "drmoradi-diet.com", StringComparison.OrdinalIgnoreCase))
                referrer = referrerUri.GetLeftPart(UriPartial.Authority) + "/";

            var result = await _dietPayment.CreatePaymentAsync(UserDietId, User.GetUserId(), User.Identity?.Name, referrer, gateway);
            switch (result.Outcome)
            {
                case DietPaymentStartOutcome.NotFoundOrNotOwned:
                    TempData[Error] = "اطلاعات رژیم پیدا نشد";
                    return RedirectToAction("Index");
                case DietPaymentStartOutcome.NotPayable:
                    return RedirectToAction("MyDiet", "UserDiet");
                case DietPaymentStartOutcome.Expired:
                    return RedirectToAction("ReviewExpiredDiet", "UserDiet", new { userDietId = UserDietId });
                case DietPaymentStartOutcome.Started when result.Payment?.data != null:
                    _logger.LogInformation("Initial diet payment request succeeded. Authority={Authority}, UserDietId={UserDietId}, UserId={UserId}", result.Payment.data.authority, UserDietId, User.GetUserId());
                    return Redirect(result.Payment.data.payment_url ?? "https://www.zarinpal.com/pg/StartPay/" + result.Payment.data.authority);
                default:
                    _logger.LogError("Initial diet payment request failed. UserDietId={UserDietId}, UserId={UserId}", UserDietId, User.GetUserId());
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
        [AllowAnonymous]
        public async Task<IActionResult> verify(string Authority, string Status, string? SaleReferenceId = null)
        {
            _logger.LogInformation("Payment gateway callback. Authority={Authority}, Status={Status}, UserId={UserId}", Authority, Status, User.GetUserId());
            if (Status == "OK")
            {
                var result = await _dietPayment.ExecuteAsync(Authority, SaleReferenceId);
                if (result.UserDiet == null)
                {
                    _logger.LogError("No diet order found for payment authority {Authority}", Authority);
                    TempData[Error] = "پرداخت پیدا نشد";
                }
                else if (result.PaymentSucceeded)
                {
                    _logger.LogInformation("Diet payment confirmed. UserDietId={UserDietId}, Authority={Authority}, FulfillmentClaimed={FulfillmentClaimed}", result.UserDiet.Id, Authority, result.FulfillmentClaimed);
                    TempData[Success] = "درخواست رژیم شما ثبت شد و حداکثر تا ۴۸ ساعت کاری آینده رژیم برای شما ارسال می‌گردد. شناسه پرداخت: " + result.Payment?.data?.ref_id;
                }
                else
                {
                    _logger.LogWarning("Diet payment was not confirmed. UserDietId={UserDietId}, Authority={Authority}", result.UserDiet.Id, Authority);
                    TempData[Error] = "پرداخت با مشکل مواجه گردیده است";
                }

                return RedirectToAction("Index", "UserPanel", "UserPanel");
            }

            if (Status == "NOK")
            {
                _logger.LogWarning("Diet payment cancelled or failed. Authority={Authority}", Authority);
                TempData[Error] = "پرداخت با مشکل مواجه گردیده است";
                return RedirectToAction("Index", "UserPanel", "UserPanel");
            }

            _logger.LogWarning("Unexpected diet payment status. Status={Status}, Authority={Authority}", Status, Authority);
            TempData[Error] = "وضعیت پرداخت معتبر نیست";
            return RedirectToAction("Index", "UserPanel", "UserPanel");
        }

        [HttpPost]
        [AllowAnonymous]
        [ActionName("verify")]
        public IActionResult VerifyBehpardakht([FromForm] string SaleOrderId, [FromForm] string SaleReferenceId, [FromForm] string ResCode)
        {
            return RedirectToAction("verify", new
            {
                Authority = SaleOrderId,
                Status = ResCode == "0" ? "OK" : "NOK",
                SaleReferenceId
            });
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
