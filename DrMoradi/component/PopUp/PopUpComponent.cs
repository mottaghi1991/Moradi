using Application.MainPage;
using Microsoft.AspNetCore.Mvc;

namespace DrMoradi.Views.Shared.component.Slider
{
    public class PopUpComponent : ViewComponent
    {
        private readonly IPopUpService _popUp;

        public PopUpComponent(IPopUpService popUp)
        {
            _popUp = popUp;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await _popUp.GetByStatusAsync(true);
            var popUp = result.FirstOrDefault();
            if (popUp == null)
            {
                // هیچ اعلانی نداریم
                return Content(string.Empty);
            }
            return View("~/Component/PopUp/_PopUp.cshtml", popUp);
        }
    }
}
