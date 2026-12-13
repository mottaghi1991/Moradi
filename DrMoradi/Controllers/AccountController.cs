using DrMoradi.Attributes;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Dto.ViewModel.User.Login;
using Application.Legacy.Enums;
using Application.Legacy.Extensions;
using Application.Admin;
using DrMoradi.Session;
using Application.Sms;
using Application.Users;
using Domain;
using Domain.User;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.CodeDom.Compiler;

using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using WebStore.Base;
using static WebStore.Base.BaseController;


namespace DrMoradi.Controllers
{
    [AllowAnonymous]
    public class AccountController : BaseController
    {
        private IUserService _user;
        private IViewRender _viewRender;
        private readonly ILogger _logger;
        private readonly ISms _sms;
        private readonly IUserOtpService _userOtp;
        private readonly IMemoryCache _memoryCache;
        private readonly IWebHostEnvironment _environment;
        public AccountController(IUserService user, IViewRender viewRender, ILoggerFactory factory, ISms sms, IUserOtpService userOtp, IMemoryCache memoryCache, IWebHostEnvironment environment)
        {
            _user = user;
            _viewRender = viewRender;
            _logger = factory.CreateLogger("Session");
            _sms = sms;
            _userOtp = userOtp;
            _memoryCache = memoryCache;
            _environment = environment;
        }


        [HttpGet]
        [Route("SMSLogin")]
        [RediretAuthenticate("/UserPanel")]
        public IActionResult SMSLogin()
        {
            ViewBag.OtpPurpose = "first-login";
            return View();
        }

        [HttpGet]
        [Route("PhonePasswordLogin")]
        [RediretAuthenticate("/UserPanel")]
        public IActionResult PhonePasswordLogin(string returnUrl = null)
        {
            return View(new PhonePasswordLoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [Route("PhonePasswordLogin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PhonePasswordLogin(PhonePasswordLoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (!await _userOtp.CanTryAsync(model.PhoneNumber))
            {
                ModelState.AddModelError(string.Empty, "تعداد تلاش‌ها بیش از حد مجاز است. کمی بعد دوباره تلاش کنید.");
                return View(model);
            }

            var user = await _user.LoginWithPhonePasswordAsync(model.PhoneNumber, model.Password);
            if (user == null)
            {
                await _userOtp.IncreaseTryAsync(model.PhoneNumber);
                ModelState.AddModelError(string.Empty, "شماره موبایل یا رمز عبور اشتباه است.");
                return View(model);
            }

            await _userOtp.ResetAsync(model.PhoneNumber);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await SignInUserAsync(user);

            var redirectUrl = GetUserRedirectUrl(model.ReturnUrl, user);
            return Redirect(redirectUrl);
        }

        [HttpGet]
        [Route("RecoverPassword")]
        public IActionResult RecoverPassword()
        {
            ViewBag.OtpPurpose = "password-recovery";
            return View("SMSLogin");
        }

        [HttpGet]
        [Route("SetPhonePassword")]
        public IActionResult SetPhonePassword()
        {
            if (!CanSetPhonePassword())
                return RedirectToAction(nameof(SMSLogin));

            return View(new SetPhonePasswordViewModel());
        }

        [HttpPost]
        [Route("SetPhonePassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPhonePassword(SetPhonePasswordViewModel model)
        {
            if (!CanSetPhonePassword())
                return RedirectToAction(nameof(SMSLogin));

            if (!ModelState.IsValid)
                return View(model);

            var userId = User.GetUserId();
            var resetUserId = HttpContext.Session.GetInt32("PhonePasswordResetUserId");
            if (resetUserId.HasValue)
                userId = resetUserId.Value;

            if (!await _user.SetPhonePasswordAsync(userId, model.Password))
                return NotFound();

            var user = await _user.GetUserByUserId(userId);
            if (user == null)
                return NotFound();

            var redirectUrl = HttpContext.Session.GetString("PhonePasswordReturnUrl");
            HttpContext.Session.Remove("PhonePasswordSetupUserId");
            HttpContext.Session.Remove("PhonePasswordResetUserId");
            HttpContext.Session.Remove("PhonePasswordReturnUrl");

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await SignInUserAsync(user);
            return Redirect(GetUserRedirectUrl(redirectUrl, user));
        }
        [HttpPost]
        [Route("Smslogin")]
        public async Task<IActionResult> Smslogin([FromBody] AcceptCodeViewModel acceptCode)
        {

            var phoneNumber = HttpContext.Session.GetString("PhoneNumber");
            _logger.LogInformation(EventIdList.Login, "SMS login attempt for phone: {PhoneNumber}", phoneNumber);
            if (!await _userOtp.CanTryAsync(phoneNumber))
            {
                _logger.LogWarning(EventIdList.Login, "Too many attempts for {PhoneNumber}. Account locked for 10 min", phoneNumber);
                return Json(JsonFailure("تعداد تلاش‌های شما بیش از حد مجاز است.کاربری شما 10 دقیقه غیرفعال گردید."));

            }

            if (!await _userOtp.UseCodeAsync(phoneNumber, acceptCode.SendCode))
            {
                await _userOtp.IncreaseTryAsync(phoneNumber);
                _logger.LogWarning(EventIdList.Login, "Invalid OTP code entered for {PhoneNumber}", phoneNumber);
                return BadRequest(JsonFailure("کد وارد شده صحیح نیست"));
            }

            await _userOtp.ResetAsync(phoneNumber);
            var otpPurpose = HttpContext.Session.GetString("OtpPurpose");
            HttpContext.Session.Remove("PhoneNumber");
            HttpContext.Session.Remove("OtpPurpose");

            if (otpPurpose == "password-recovery")
            {
                var recoveryUser = await _user.GetUserByUserNameAsync(phoneNumber);
                if (recoveryUser == null || recoveryUser.IsAdmin || !_user.HasPhonePassword(recoveryUser))
                    return BadRequest(JsonFailure("برای این شماره بازیابی رمز در دسترس نیست. اگر هنوز رمز نساخته‌اید، از ورود پیامکی استفاده کنید."));

                HttpContext.Session.SetInt32("PhonePasswordResetUserId", recoveryUser.ItUserId);
                HttpContext.Session.SetString("PhonePasswordReturnUrl", "/UserPanel/DietProfile/Choose");
                return Json(JsonSuccess("شماره تأیید شد", redirectUrl: Url.Content("~/SetPhonePassword")));
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var user = await _user.GetOrCreateUserAsync(phoneNumber);

            if (user.IsAdmin)
                return BadRequest(JsonFailure("برای ورود مدیر از صفحه ورود مدیریت استفاده کنید."));

            if (!string.IsNullOrEmpty(acceptCode.ReturnUrl) &&
                (acceptCode.ReturnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) ||
                 acceptCode.ReturnUrl.StartsWith("/Account", StringComparison.OrdinalIgnoreCase) ||
                 acceptCode.ReturnUrl.StartsWith("/UserPanel/UserDiet/MyDiet", StringComparison.OrdinalIgnoreCase)))
            {
                acceptCode.ReturnUrl = "/UserPanel/DietProfile/Choose";
            }

            var redirectUrl = GetUserRedirectUrl(acceptCode.ReturnUrl, user);

            // A verified phone number is a valid sign-in method even when the account
            // already has a password. Only first-time SMS users need to set one.
            if (_user.HasPhonePassword(user))
            {
                await SignInUserAsync(user);
                _logger.LogInformation(EventIdList.Login, "User {UserId} with phone {PhoneNumber} signed in via SMS", user.ItUserId, phoneNumber);
                return Json(JsonSuccess("ورود موفق", redirectUrl: redirectUrl));
            }

            HttpContext.Session.SetInt32("PhonePasswordSetupUserId", user.ItUserId);
            HttpContext.Session.SetString("PhonePasswordReturnUrl", redirectUrl);

            await SignInUserAsync(user);
            _logger.LogInformation(EventIdList.Login, "User {UserId} with phone {PhoneNumber} verified and signed in via SMS", user.ItUserId, phoneNumber);
            return Json(JsonSuccess("ورود موفق؛ برای تکمیل راه‌اندازی حساب رمز عبور تعیین کنید.", redirectUrl: Url.Content("~/SetPhonePassword")));

        }

        private async Task SignInUserAsync(MyUser user)
        {
            AuthorizationSessionCache.Clear(HttpContext.Session);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.ItUserId.ToString()),
                new(ClaimTypes.Name, user.FullName ?? ""),
                new(ClaimTypes.Role, "User")
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            await HttpContext.SignInAsync(principal, new AuthenticationProperties { IsPersistent = true });
        }

        [HttpPost]
        [Route("SendCode")]
        public async Task<IActionResult> SendCode([FromBody] SmsLoginViModel? loginViewModel)
        {
            if (loginViewModel == null || !ModelState.IsValid)
            {
                var invalidFields = ModelState.Where(entry => entry.Value?.Errors.Count > 0)
                    .Select(entry => entry.Key).ToArray();
                _logger.LogWarning(EventIdList.Login, "Invalid model state in SendCode. Fields: {Fields}", string.Join(", ", invalidFields));
                return BadRequest(new { success = false, message = "شماره موبایل را به شکل صحیح وارد کنید." });
            }
            _logger.LogInformation(EventIdList.Login, "User requested SendCode for phone: {PhoneNumber}", loginViewModel.PhoneNumber);
            try
            {
                HttpContext.Session.SetString("PhoneNumber", loginViewModel.PhoneNumber);
                HttpContext.Session.SetString("OtpPurpose", loginViewModel.Purpose == "password-recovery" ? "password-recovery" : "first-login");
                //محدودیت تعداد تلاش‌ها (Rate Limiting):
                string SendKey = $"LastCodeSend_{loginViewModel.PhoneNumber}";
                if (_memoryCache.TryGetValue<DateTime>(SendKey, out var LastSentTime))
                {
                    var SecondPassed = (DateTime.UtcNow - LastSentTime).TotalSeconds;
                    if (SecondPassed < 60)
                    {
                        _logger.LogWarning(EventIdList.Login, "SendCode too soon for {PhoneNumber}. Wait {Seconds} more seconds", loginViewModel.PhoneNumber, 60 - (int)SecondPassed);
                        return BadRequest(new { success = false, message = $"لطفاً {60 - (int)SecondPassed} ثانیه دیگر تلاش کنید." });

                    }

                }
                _memoryCache.Set(SendKey, DateTime.UtcNow, TimeSpan.FromMinutes(2));

                var Code =Application.Legacy.Extensions.CodeGenerator.Generate();
                if (!_environment.IsDevelopment())
                {
                var response = await _sms.SendSms(loginViewModel.PhoneNumber, 553170, Code);
                if (response == null || response.Status >= 400)
                {
                    _logger.LogError(EventIdList.Login, "SMS sending failed for {PhoneNumber}", loginViewModel.PhoneNumber);
                    return BadRequest(new { success = false, message = "ورود ناموفق. لطفاً دوباره تلاش کنید." });

                }
                }
                var createdAt = DateTime.UtcNow;
                var result =await _userOtp.insertAsync(new Domain.SMS.UserOtp()
                {
                    Code = Code,
                    CreateAt = createdAt,
                    IsUsed = false,
                    ExpireAt = createdAt.AddMinutes(_environment.IsDevelopment() ? 15 : 2),
                    PhoneNumber = loginViewModel.PhoneNumber
                });
                if (!result)
                {
                    _logger.LogError(EventIdList.Login, "Failed to insert OTP for {PhoneNumber}", loginViewModel.PhoneNumber);
                    return BadRequest(new { success = false, message = "ارسال پیامک با مشکل مواجه شده است." });
                }
                _logger.LogInformation(EventIdList.Login,
                    _environment.IsDevelopment() ? "Development OTP generated and stored for {PhoneNumber}" : "OTP code sent successfully to {PhoneNumber}",
                    loginViewModel.PhoneNumber);
                if (_environment.IsDevelopment())
                    return Ok(new { success = true, message = "کد ورود تولید و در دیتابیس ذخیره شد؛ ارسال پیامک در محیط توسعه غیرفعال است." });
                return Ok(new { success = true, message = "کد با موفقیت ارسال گردید" });
            }
            catch (Exception e)
            {
                _logger.LogError(EventIdList.Login, e, "Exception in SendCode for {PhoneNumber}", loginViewModel.PhoneNumber);
                return BadRequest(new { success = false, message = "ارسال پیامک با مشکل مواجه شده است." });

            }


        }
        [HttpPost]
        [Route("ReSendCode")]
        public async Task<IActionResult> ReSendCode()
        {
            var phoneNumber = HttpContext.Session.GetString("PhoneNumber");
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return BadRequest(new { success = false, message = "نشست ورود منقضی شده است؛ دوباره شماره را وارد کنید." });

            _logger.LogInformation(EventIdList.Login, "Resend OTP requested for {PhoneNumber}", phoneNumber);
            string sendKey = $"LastCodeSend_{phoneNumber}";
            if (_memoryCache.TryGetValue<DateTime>(sendKey, out var lastSentTime))
            {
                var secondsPassed = (DateTime.UtcNow - lastSentTime).TotalSeconds;
                if (secondsPassed < 60)
                    return BadRequest(new { success = false, message = $"لطفاً {60 - (int)secondsPassed} ثانیه دیگر تلاش کنید." });
            }

            _memoryCache.Set(sendKey, DateTime.UtcNow, TimeSpan.FromMinutes(2));
            var Code = Application.Legacy.Extensions.CodeGenerator.Generate();
            if (!_environment.IsDevelopment())
            {
            var response = await _sms.SendSms(phoneNumber, 553170, Code);
            if (response == null || response.Status >= 400)
            {
                _logger.LogError(EventIdList.Login, "Resend OTP failed for {PhoneNumber}", phoneNumber);
                return BadRequest(new { success = false, message = "ورود ناموفق. لطفاً دوباره تلاش کنید." });

            }
            }
            var createdAt = DateTime.UtcNow;
            var result =await _userOtp.insertAsync(new Domain.SMS.UserOtp()
            {
                Code = Code,
                CreateAt = createdAt,
                IsUsed = false,
                ExpireAt = createdAt.AddMinutes(_environment.IsDevelopment() ? 15 : 2),
                PhoneNumber = phoneNumber
            });
            if (!result)
            {
                _logger.LogError(EventIdList.Login, "Failed to insert OTP in ReSendCode for {PhoneNumber}", phoneNumber);
                return BadRequest(new { success = false, message = "ارسال پیامک با مشکل مواجه شده است." });
            }
            _logger.LogInformation(EventIdList.Login,
                _environment.IsDevelopment() ? "Development OTP regenerated and stored for {PhoneNumber}" : "OTP resent successfully to {PhoneNumber}",
                phoneNumber);
            if (_environment.IsDevelopment())
                return Ok(new { success = true, message = "کد ورود جدید تولید و در دیتابیس ذخیره شد؛ ارسال پیامک در محیط توسعه غیرفعال است." });
            return Ok(new { success = true, message = "کد با موفقیت ارسال گردید" });

        }
      

        
        [Route("Logout")]
        public IActionResult LogOut()
        {
            _logger.LogInformation(EventIdList.Login, "User logged out. Session cleared");
            HttpContext.Session.Clear();
            HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Index", "Home");
        }
        [Route("Login")]
        [RediretAuthenticate("/Admin")]
        public IActionResult Login()
        {
            _logger.LogInformation(EventIdList.Login, "Admin login page requested");
            CreateLoginCaptcha();
            return View(new LoginViewModel { IsRemember = true });

        }

        [HttpPost]
        [Route("Login")]
        public async Task<IActionResult> Login(LoginViewModel loginViewModel)
        {
            var expectedCaptcha = HttpContext.Session.GetString("AdminLoginCaptcha");
            HttpContext.Session.Remove("AdminLoginCaptcha");
            if (string.IsNullOrWhiteSpace(expectedCaptcha)
                || !string.Equals(loginViewModel.CaptchaAnswer?.Trim(), expectedCaptcha, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(loginViewModel.CaptchaAnswer), "پاسخ کپچا درست نیست یا منقضی شده است.");
                CreateLoginCaptcha();
                return View(loginViewModel);
            }

            if (!ModelState.IsValid)
            {
                _logger.LogWarning(EventIdList.Login, "Invalid model state in admin login");
                CreateLoginCaptcha();
                return View(loginViewModel);
            }

            var user = await _user.LoginCheckAsync(loginViewModel);
            if (user == null || !user.IsAdmin)
            {
                if (user != null)
                {
                    _logger.LogWarning(EventIdList.Login,
                        "Non-admin account attempted administrator login. UserId={UserId}",
                        user.ItUserId);
                }
                ModelState.AddModelError("UserName", "نام کاربری یا رمز عبور اشتباه می باشد");
                CreateLoginCaptcha();
                return View(loginViewModel);
            }
            else
            {
                AuthorizationSessionCache.Clear(HttpContext.Session);
                var claims = new List<Claim>()
                {
                    new Claim(ClaimTypes.NameIdentifier,user.ItUserId.ToString()),
                    new Claim(ClaimTypes.Name,user.UserName),
                    new Claim(ClaimTypes.Role,"Admin")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);
                var Properties = new AuthenticationProperties()
                {
                    IsPersistent = loginViewModel.IsRemember
                };
               await HttpContext.SignInAsync(principal, Properties);
                _logger.LogInformation(EventIdList.Login, "Admin user {UserId} logged in successfully", user.ItUserId);
                return RedirectToAction("Index", "AdminHome", new { area = "Admin" });
            }

        }


        private void CreateLoginCaptcha()
        {
            var first = RandomNumberGenerator.GetInt32(2, 10);
            var second = RandomNumberGenerator.GetInt32(1, 10);
            HttpContext.Session.SetString("AdminLoginCaptcha", (first + second).ToString());
            ViewBag.LoginCaptchaQuestion = $"{first} + {second} = ؟";
        }

        private bool CanSetPhonePassword()
        {
            if (HttpContext.Session.GetInt32("PhonePasswordResetUserId").HasValue)
                return true;

            var userId = User.GetUserId();
            return User.Identity?.IsAuthenticated == true
                && userId > 0
                && HttpContext.Session.GetInt32("PhonePasswordSetupUserId") == userId;
        }

        private string GetUserRedirectUrl(string returnUrl, MyUser user)
        {
            if (string.IsNullOrWhiteSpace(user.FullName))
                return Url.Content("~/UserPanel/UserPanel/Fillform");

            if (!string.IsNullOrWhiteSpace(returnUrl)
                && Url.IsLocalUrl(returnUrl)
                && !returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
                && !returnUrl.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
                && !returnUrl.StartsWith("/UserPanel/UserDiet/MyDiet", StringComparison.OrdinalIgnoreCase))
            {
                return returnUrl;
            }

            return Url.Content("~/UserPanel/DietProfile/Choose");
        }



        private object JsonSuccess(string message, string redirectUrl) => new
        {
            success = true,
            message,
            redirectUrl
        };

        private object JsonFailure(string message) => new
        {
            success = false,
            message
        };
    }
}

