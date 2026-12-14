using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Application.Dr;
using Application.MainPage;
using Application.Users;
using Application.MainPage;
using Domain;
using Domain.Dr;
using Domain.Main;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WebStore.Base;

namespace DrMoradi.Controllers
{
    [AllowAnonymous]
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ISiteSettingsService _siteSettings;
        private readonly IGetDietDetailPageUseCase _dietDetailPage;
        private readonly IGetContactPageUseCase _contactPage;
        private readonly ICalculateBmiUseCase _calculateBmi;
        private readonly IDietService _diet;
        private readonly ICommentService _comment;
        private readonly IHomeCommentUseCase _homeComments;
      

        public HomeController(ILogger<HomeController> logger, ISiteSettingsService siteSettings, IDietService diet, ICommentService comment, IGetDietDetailPageUseCase dietDetailPage, IGetContactPageUseCase contactPage, ICalculateBmiUseCase calculateBmi, IHomeCommentUseCase homeComments)
        {
            _logger = logger;
            _siteSettings = siteSettings;
            _dietDetailPage = dietDetailPage;
            _contactPage = contactPage;
            _calculateBmi = calculateBmi;
            _homeComments = homeComments;
            _diet = diet;
            _comment = comment;
     
        }
        public async Task<IActionResult> Index()
        {
            //var assemblyName = typeof(HomeController).Assembly.FullName;
            var setting = await _siteSettings.GetAsync();
            return View(setting);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [Route("/Error")]
        public IActionResult Error()
        {
            return View(new ErrorViewModel()
            {
                RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier,

            });
        }
        [HttpGet]
        public async Task<IActionResult> DietDetail(int DietId)
        {
            var page = await _dietDetailPage.ExecuteAsync(DietId);
            return page == null ? NotFound() : View(page);
        }
        [Route("/NotFound")]
        public IActionResult NotFound(string Path)
        {

            _logger.LogWarning(eventId: EventIdList.NotFound, "(Not Found)UserId={UserId} with Path={Path} ", User.GetUserId(), Path);
            return View();
        }
        [HttpGet]
        [Route("/AccessDenied")]
        public IActionResult AccessDenied()
        {
            return View();
        }
        [HttpGet]
        [Route("/Contact")]
        public async Task<IActionResult> Contact()
        {
            return View(await _contactPage.ExecuteAsync());
        }


        [Route("/Diets")]
        public async Task<IActionResult> Diets()
        {
            return View(await _diet.GetAllByActiveAsync(true));
        }
        [Route("/BMI")]
        [HttpGet]
        public async Task<IActionResult> BMI()
        {
            return View();
        }
        [HttpPost]
        public IActionResult BMI(BMI model)
        {
            if (!ModelState.IsValid)
            {


                // پاسخ خطا به صورت JSON و با وضعیت 400
                return BadRequest(new { Success = false, Message = "اطلاعات کامل وارد نشده." });
            }
            return Json(_calculateBmi.Execute(model));
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UsualComment(UsualComentVM comment)
        {
            if (!ModelState.IsValid)
            {
                comment.status = "false";
                return ViewComponent("CommentComponent", new { model = comment });
            }
            var result = await _homeComments.AddUsualCommentAsync(comment);
            if (result)
            {
                comment.status = "true";
                return ViewComponent("CommentComponent", new { model = comment });

            }

            comment.status = "false";
            return ViewComponent("CommentComponent", new { model = comment });
        }
        [HttpPost]
        public async Task<IActionResult> SubmitComment(string message, int Id,EntityType type)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return Json(new { success = false, message = "پیام نمی‌تواند خالی باشد" });
            }

            try
            {
                var result = await _homeComments.AddCommentAsync(message, User.GetUserId(), Id, type);
                if (result)
                    return Json(new { success = true, message = "پیام شما با موفقیت ثبت شد" });
                else
                    return Json(new { success = false, message = "خطایی در ثبت پیام رخ داد" });

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to submit comment for entity {EntityId} of type {EntityType}", Id, type);
                return Json(new { success = false, message = "خطایی در ثبت پیام رخ داد" });
            }
        }
        [HttpGet]
        [Route("Rules")]
        public async Task<IActionResult> Rules()
        {

            return View(await _comment.Getrule());
        }
        [Route("About")]
        public IActionResult About()
        {
            return View();
        }
      public async Task<IActionResult> Replay(string Text,int ParentId,int EntityId,EntityType EntityType)
        {
            if(string.IsNullOrWhiteSpace(Text))
            {
                TempData[BaseController.Error] = "وارد کردن پاسخ اجباری می باشد";
                return RedirectToAction("DietDetail", new { DietId = EntityId });
            }
            var result = await _homeComments.ReplyAsync(Text, User.GetUserId(), ParentId, EntityId, EntityType);
            if(result)
                TempData[Success] = "نظر شما با موفقیت ثبت گردید";
            else
                TempData[BaseController.Error] = "متأسفیم! هنگام ثبت نظر مشکلی پیش آمد. لطفاً بعداً دوباره امتحان کنید. ";

            return RedirectToAction("DietDetail", new { DietId = EntityId });
        }
        public async Task<IActionResult> Question()
        {
            return View(await _comment.GetAllQuestion());
        }

    }
}
