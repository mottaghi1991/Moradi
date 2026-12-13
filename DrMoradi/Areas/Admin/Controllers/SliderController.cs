using AutoMapper;
using Application.Legacy.Dto.ViewModel.main;
using Application.Legacy.Extensions;
using Application.Files;
using Application.MainPage;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers
{
    [Area(AreaName.Admin)]
    public class SliderController : BaseController
    {
        private readonly ISliderService _sliderService;
        private readonly IMapper _mapper;
        private readonly IFileStorage _fileStorage;

        public SliderController(ISliderService sliderService, IMapper mapper, IFileStorage fileStorage)
        {
            _sliderService = sliderService;
            _mapper = mapper;
            _fileStorage = fileStorage;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _sliderService.GetAllAsync());
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int SliderId)
        {
            var obj = await _sliderService.GetByIdAsync(SliderId);
            if (obj == null) return NotFound();

            return View(_mapper.Map<SliderEditVm>(obj));
        }
        [HttpPost]
        public async Task<IActionResult> Edit(SliderEditVm slider)
        {
            var old = await _sliderService.GetByIdAsync(slider.Id);
            if (old == null) return NotFound();
            foreach (var (field, file) in new[]
            {
                (nameof(slider.DesktopFileImage), slider.DesktopFileImage),
                (nameof(slider.MobileFileImage), slider.MobileFileImage)
            })
            {
                if (file != null && ImageUploadValidation.Validate(file) is string error)
                    ModelState.AddModelError(field, error);
            }
            if (!ModelState.IsValid)
                return View(slider);
            if (slider.DesktopFileImage != null)
            {
                string filename = _fileStorage.GetFileName(slider.DesktopFileImage);
                var uploadfile = _fileStorage.UploadFile(slider.DesktopFileImage, filename, "Slider");
                if (!uploadfile.Success)
                {
                    ModelState.AddModelError(nameof(slider.DesktopFileImage), "بارگذاری تصویر با مشکل مواجه شد.");
                    return View(slider);
                }
                old.DesktopFile = uploadfile.FilePath;
            }

            if (slider.MobileFileImage != null)
            {
                string filename = _fileStorage.GetFileName(slider.MobileFileImage);
                var uploadfile = _fileStorage.UploadFile(slider.MobileFileImage, filename, "Slider");
                if (!uploadfile.Success)
                {
                    ModelState.AddModelError(nameof(slider.MobileFileImage), "بارگذاری تصویر با مشکل مواجه شد.");
                    return View(slider);
                }
                old.MobileFile = uploadfile.FilePath;
            }
            old.DesktopDescript = slider.DesktopDescript;
            old.MobileDescript = slider.MobileDescript;
            old.Link = slider.Link;

            var result = await _sliderService.UpdateAsync(old);
            if (result)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            TempData[Error] = ErrorMessage;
            return View(slider);
        }
    }
}
