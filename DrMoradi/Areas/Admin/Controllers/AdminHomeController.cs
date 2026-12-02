using AutoMapper;
using Application.Legacy.Dto.ViewModel.User;
using Application.Users;
using Microsoft.AspNetCore.Mvc;
using Application.Legacy.Extensions;
using WebStore.Base;
using Application.Admin.Reports;
namespace PersonalSite.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class AdminHomeController : BaseController
    {
        private readonly IUserService _User;
        private readonly IMapper _mapper;
        private readonly IAdminReportsUseCase _reports;
        public AdminHomeController(IUserService user, IMapper mapper, IAdminReportsUseCase reports)
        {
            _User = user;
            _mapper = mapper;
            _reports = reports;
        }
        [Route("Admin")]
        public async Task<IActionResult> Index()
        {
            return View(await _reports.GetAsync(null, null));
      
        }

        [HttpGet]
        public async Task<IActionResult> Reports(string? from, string? to, bool financial = false)
        {
            if (financial)
                return View("Financial", await _reports.GetFinancialAsync(from, to));

            return View(await _reports.GetAsync(from, to));
        }

        [HttpGet]
        public async Task<IActionResult> Stages(string? from, string? to, int? gender, int? dietId)
        {
            return View(await _reports.GetRecipientAnalyticsAsync(new StageFilter(from, to, gender, dietId)));
        }

        [HttpGet]
        public async Task<IActionResult> ChartReports(string? from, string? to)
        {
            return View(await _reports.GetChartAsync(from, to));
        }
        public async Task<IActionResult> AdminList()
        {
            return View(await _User.GetAllAdminAsync());

        }
        [HttpGet]
        public async Task<IActionResult> ChangePassword(string UserName)
        {
            var obj = await _User.GetUserByUserNameAsync(UserName);
            if (obj is null) return NotFound();
            return View(_mapper.Map<RegisterViewModel>(obj));
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var obj = await _User.GetUserByUserNameAsync(model.UserName);
            if (obj is null) return NotFound();
            obj.PassWord= PasswordHelper.EncodePasswordMD5(model.PassWord);
            var Result=await _User.UpdateAsync(obj);
            if(Result!=null)
            {
                TempData[Success]=SuccessMessage;
                return RedirectToAction("AdminList");
            }
            TempData[Error]=ErrorMessage;
            return View(model);

        }


    }
}
