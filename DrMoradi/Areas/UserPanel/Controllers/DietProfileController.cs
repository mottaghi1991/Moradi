using Application.Dr;
using Application.Legacy.Dto.ViewModel.User;
using Application.Legacy.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebStore.Base;

namespace DrMoradi.Areas.UserPanel.Controllers;

[Area("UserPanel")]
[Authorize]
public class DietProfileController : BaseController
{
    private readonly IDietProfileService _profiles;
    private readonly IGetDietProfilePageQuery _getPage;
    private readonly IGetDietProfileManagementPageQuery _managementPage;

    public DietProfileController(IDietProfileService profiles, IGetDietProfilePageQuery getPage, IGetDietProfileManagementPageQuery managementPage)
    {
        _profiles = profiles;
        _getPage = getPage;
        _managementPage = managementPage;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? returnUrl = null)
    {
        var userId = User.GetUserId();
        var page = await _getPage.Execute(userId);
        if (page == null)
            return Unauthorized();

        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(new DietProfilePageVm { Profiles = page.Profiles });
    }

    [HttpGet]
    public async Task<IActionResult> Choose()
    {
        var userId = User.GetUserId();
        var page = await _getPage.Execute(userId);
        if (page == null)
            return Unauthorized();

        var selfProfile = page.SelfProfile;
        var profiles = page.Profiles;
        if (profiles.Count <= 1)
        {
            HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, selfProfile.Id);
            return RedirectToAction("MyDiet", "UserDiet");
        }

        return View(profiles);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DietProfilePageVm model, string? returnUrl = null)
    {
        returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewBag.ReturnUrl = returnUrl;
        var userId = User.GetUserId();
        var profiles = await _managementPage.ExecuteAsync(userId);
        if (profiles == null)
            return Unauthorized();

        if (!ModelState.IsValid)
        {
            model.Profiles = profiles;
            return View("Index", model);
        }

        var profile = await _profiles.CreateAsync(
            userId,
            model.Form.FullName,
            model.Form.Relationship,
            model.Form.Gender,
            model.Form.BirthDate);

        if (profile == null)
        {
            ModelState.AddModelError(string.Empty, "ساخت پروفایل انجام نشد. اطلاعات را بررسی کنید.");
            model.Profiles = profiles;
            return View("Index", model);
        }

        TempData["Success"] = returnUrl != null ? "فرد جدید اضافه شد." : "فرد جدید اضافه شد و انتخاب شد.";
        if (returnUrl != null)
            return LocalRedirect(returnUrl);

        HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, profile.Id);
        return RedirectToAction("MyDiet", "UserDiet");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(int profileId)
    {
        var profile = await _profiles.GetProfileAsync(User.GetUserId(), profileId);
        if (profile == null)
            return NotFound();

        HttpContext.Session.SetInt32(DietProfileSession.ActiveProfileId, profile.Id);
        return RedirectToAction("MyDiet", "UserDiet");
    }
}
