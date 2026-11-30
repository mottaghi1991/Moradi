using System.Threading.Tasks;
using Application.Users;
using Microsoft.AspNetCore.Mvc;

namespace WebStore.Areas.UserPanel.Views.Component
{
    public class UserPanelSidebar : ViewComponent
    {
        private readonly IUserService _users;

        public UserPanelSidebar(IUserService users)
        {
            _users = users;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("~/Areas/UserPanel/Views/Component/UserPanelSidebar.cshtml", await _users.GetUserPanelAsync(User.Identity?.Name));
        }
    }
}
