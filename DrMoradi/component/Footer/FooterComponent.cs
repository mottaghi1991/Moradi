using Application.Legacy.Dto.ViewModel.SettingDto;
using Application.Admin;
using Application.Dr;
using Application.MainPage;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DrMoradi.Views.Shared.component.Footer
{
    public class FooterComponent:ViewComponent
    {
        private readonly ISiteSettingsService _siteSettings;
        private readonly IDietService _diet;

        public FooterComponent(ISiteSettingsService siteSettings, IDietService diet)
        {
            _siteSettings = siteSettings;
            _diet = diet;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var vm = new ShowFooterVM
            {
                setting = await _siteSettings.GetAsync(),
                Diet = await _diet.GetAllByActiveAsync(true)
            };

            return View("~/Component/Footer/_SiteFooter.cshtml", vm);
        }
    }
}
