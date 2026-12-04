using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Legacy.Extensions;
using DrMoradi.Session;
using Microsoft.AspNetCore.Authorization;
using Domain.User;
using Domain.User.Permission;
using Application.Admin;
using Application.Users;
using Application.Admin;

namespace PersonalSite.Areas.Admin.Component.Menu
{
    [Authorize]
    public class FillMenu : ViewComponent
    {
        private IPermissionListService _permisionList;
        private IUserService _user;

        public FillMenu(IPermissionListService permisionList, IUserService user)
        {
            _permisionList = permisionList;
            _user = user;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {

            var userId = HttpContext.User.GetUserId();
            IEnumerable<PermissionList> menus = new List<PermissionList>();
            var cachedMenus = HttpContext.Session.GetData<List<PermissionList>>(AuthorizationSessionCache.MenusKey);
            var cachedUserId = HttpContext.Session.GetInt32(AuthorizationSessionCache.MenusUserIdKey);
            if (cachedMenus == null || cachedUserId != userId)
            {
                menus = await _permisionList.UserMenuAsync(userId);
                HttpContext.Session.SetData(AuthorizationSessionCache.MenusKey, menus);
                HttpContext.Session.SetInt32(AuthorizationSessionCache.MenusUserIdKey, userId);
            }
            else
            {
                menus = cachedMenus;
            }



            return View("/Areas/Admin/Component/Menu/MyFillMenu.cshtml", menus);
        }
    }
}
