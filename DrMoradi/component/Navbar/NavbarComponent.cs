using Application.Dr;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DrMoradi.Views.Shared.component.Diet
{
    public class NavbarComponent:ViewComponent
    {
        private readonly IDietService _diet;

        public NavbarComponent(IDietService diet)
        {
            _diet = diet;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await _diet.GetAllByActiveAsync(true);
            return View("~/Component/Navbar/_Navbar.cshtml", result);
        }
    }
}
