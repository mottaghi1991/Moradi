using Application.MainPage;
using Microsoft.AspNetCore.Mvc;

namespace DrMoradi.Views.Shared.component.Slider
{
    public class SliderComponent:ViewComponent
    {
        private readonly ISliderService _sliderService;

        public SliderComponent(ISliderService sliderService)
        {
            _sliderService = sliderService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await _sliderService.GetAllAsync();
            return View("~/Component/Slider/_Slider.cshtml", result);
        }
    }
}
