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
        private readonly IGetSiteSettingsUseCase _getSiteSettings;
        private readonly IDiet _diet;

        public FooterComponent(IGetSiteSettingsUseCase getSiteSettings, IDiet diet)
        {
            _getSiteSettings = getSiteSettings;
            _diet = diet;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var vm = new ShowFooterVM
            {
                setting = await _getSiteSettings.ExecuteAsync(),
                Diet = await _diet.GetAllByActiveAsync(true)
            };

            return View("~/Component/Footer/_SiteFooter.cshtml", vm);
        }
    }
}
