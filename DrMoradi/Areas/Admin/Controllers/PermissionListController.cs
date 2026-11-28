using Domain.User.Permission;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Application.Legacy.Enums;
using Application.Legacy.Extensions;
using Domain;
using Domain.User;
using Microsoft.Extensions.Logging;
using EventId = Domain.EventIdList;
using Application.Admin;
using WebStore.Base;
using Application.Admin;

namespace PersonalSite.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class PermissionListController : BaseController
    {
        private IPermisionList _permisionList;
                
        private ILogger _logger;

        public PermissionListController(IPermisionList permisionList, ILogger<PermissionListController> logger)
        {
            _permisionList = permisionList;
            _logger = logger;
        }
        [HttpGet]
        public async Task<IActionResult> ShowPermision(string MyArea, string SearchController)
        {
            var obj1 = await _permisionList.GetAllAsync();
            if (!obj1.Any())
            {
                return RedirectToAction("insertArea");
            }
            if (MyArea == null)
            {
                ViewBag.Area = new SelectList(await _permisionList.GetAllAreaAsync(), "Value", "Text");
                ViewBag.Controller = new SelectList(await _permisionList.GetControllerByAreaAsync(MyArea), "Value", "Text", SearchController);
                return View(await _permisionList.GetAllAsync());
            }
           
            ViewBag.Area = new SelectList(await _permisionList.GetAllAreaAsync(), "Value", "Text", MyArea);
            ViewBag.Controller = new SelectList(await _permisionList.GetControllerByAreaAsync(MyArea), "Value", "Text", SearchController);
            var obj =await _permisionList.GetPermisionByAreaAndControllerAsync(MyArea, SearchController);
            return View(obj);


        }
        [HttpGet]
        public async Task<IActionResult> Edit(int Id)
        {
            var result =await _permisionList.GetByIdAsync(Id);
            if (result == null)
            {
                _logger.LogWarning(EventId.NotFound, "User With UserId={UserId} search Id={ItemId} and not Found ", User.GetUserId(), Id);
                return NotFound();
            }

            await PrepareEditViewAsync(result, result.Status == (int)MenuStatus.menu ? result.ParentId : null);

            return View(result);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(PermissionList permissionList)
        {
            var obj = await _permisionList.GetByIdAsync(permissionList.Id);
            if (obj == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await PrepareEditViewAsync(obj, permissionList.ParentId);
                return View(obj);
            }

            obj.Radif = permissionList.Radif;
            obj.Descript = permissionList.Descript;

            var hasRoute = obj.Area != null || obj.ControllerName != null || obj.ActionName != null;
            var isAreaRoot = obj.Area != null && obj.ControllerName == null && obj.ActionName == null;
            var isLegacyPermissionRoot = !hasRoute && obj.ParentId == 0 && obj.Status == (int)MenuStatus.permission;
            var isMenuGroup = !hasRoute && obj.Status == (int)MenuStatus.menu;

            if (isAreaRoot || isLegacyPermissionRoot)
            {
                obj.ParentId = 0;
                obj.Status = (int)MenuStatus.permission;
            }
            else if (isMenuGroup)
            {
                if (permissionList.ParentId.HasValue)
                {
                    var menuParent = await _permisionList.GetByIdAsync(permissionList.ParentId.Value);
                    if (!IsMenuGroup(menuParent))
                    {
                        ModelState.AddModelError("ParentId", "یک گروه منوی معتبر انتخاب کن.");
                        await PrepareEditViewAsync(obj, permissionList.ParentId);
                        return View(obj);
                    }

                    obj.ParentId = menuParent.Id;
                }
                else
                {
                    obj.ParentId = null;
                }
                obj.Status = (int)MenuStatus.menu;
            }
            else if (permissionList.Status.HasValue && Enum.IsDefined(typeof(MenuStatus), permissionList.Status.Value))
            {
                obj.Status = permissionList.Status;
                if (obj.Status == (int)MenuStatus.menu)
                {
                    var menuParent = permissionList.ParentId.HasValue
                        ? await _permisionList.GetByIdAsync(permissionList.ParentId.Value)
                        : null;
                    if (!IsMenuGroup(menuParent))
                    {
                        ModelState.AddModelError("ParentId", "یک گروه منوی معتبر انتخاب کن.");
                        await PrepareEditViewAsync(obj, permissionList.ParentId);
                        return View(obj);
                    }

                    obj.ParentId = menuParent.Id;
                }
                else
                {
                    // مسیرهای Permission و System همیشه در درخت واقعی Area/Controller/Action می‌مانند.
                    obj.ParentId = await _permisionList.GetRouteParentIdAsync(obj);
                }
            }
            else
            {
                ModelState.AddModelError("Status", "نوع این مسیر را انتخاب کن.");
                await PrepareEditViewAsync(obj, permissionList.ParentId);
                return View(obj);
            }

            var Result = await _permisionList.UpdateAsync(obj);
            if (Result != null)
            {
                TempData[Success] = "عملیات با موفقیت ثبت گردید";
                return RedirectToAction("ShowPermision", new { MyArea = Result.Area, SearchController = Result.ControllerName });
            }

            TempData[Error] = "عملیات با خطا مواجه شد.";
            return RedirectToAction("ShowPermision", new { MyArea = obj.Area, SearchController = obj.ControllerName });
        }

        private static bool IsMenuGroup(PermissionList menu)
        {
            return menu != null
                && menu.Status == (int)MenuStatus.menu
                && menu.Area == null
                && menu.ControllerName == null
                && menu.ActionName == null
                && menu.ParentId == null;
        }

        private async Task PrepareEditViewAsync(PermissionList permissionList, int? selectedMenuParentId)
        {
            ViewBag.MenuParents = new SelectList(
                await _permisionList.HeadMenuAsync(),
                "Value",
                "Text",
                selectedMenuParentId);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int Id)
        {
            if (Id == null)
            {
                return BadRequest();
            }
            var result =await _permisionList.GetByIdAsync(Id);
            if (result == null)
            {
                return NotFound();
            }

           await _permisionList.DeleteAsync(result);
            return RedirectToAction("ShowPermision");
        }




        public async Task<IActionResult> insertArea()
        {
            var ali = _permisionList.ActionAndControllerNamesList();
           await _permisionList.insertAreaAsync(ali);
            //await  _permisionList.setPermissionsettingAsync(await _permisionList.GetAllAsync());
            return RedirectToAction("ShowPermision");
        }

        [HttpGet]
        public async Task<JsonResult> FillParent(int Id)
        {
            if (Id == (int)MenuStatus.permission)
            {
                var result = new SelectList(await _permisionList.PermissionHeadListAsync(), "Value", "Text");

                return Json(result);
            }
            else
            {
                var result = new SelectList(await _permisionList.HeadMenuAsync(), "Value", "Text");

                return Json(result);
            }

        }
        public async Task<JsonResult> FillController(int Id)
        {
            var result = new SelectList(await _permisionList.GetContrllersOfAreaAsync(Id), "Value", "Text");

            return Json(result);
        }
        [HttpGet]
        public async Task<JsonResult> GetController(string MyArea)
        {
            var obj = new SelectList(await _permisionList.GetControllerByAreaAsync(MyArea), "Value", "Text");
            return Json(obj);
        }

        public async Task<IActionResult> MenuList()
        {
            ViewBag.MenuList = new SelectList(await _permisionList.GetAllMenuAsync(), "Id", "Descript");

            var obj =await _permisionList.GetAllMenuAsync();
            return View(obj);
        }
        [HttpGet]
        public IActionResult AddParentMenu()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> AddParentMenu(PermissionList permissionList)
        {
            if (!ModelState.IsValid)
            {
                return View(permissionList);
            }

            var result =await _permisionList.InsertHeadMenuAsync(permissionList);

            if (result != null)
            {
                TempData[Success] = "عملیات با موفقیت ثبت گردید";
                return RedirectToAction("MenuList", new { ParentMenuId = result.Id });
            }

            TempData[Error] = "عملیات با خطا مواجه شد .";
            return RedirectToAction("MenuList", new { ParentMenuId = result.Id });
        }
    }
}
