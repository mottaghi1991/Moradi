using AutoMapper;
using Application.Legacy.Dto.ViewModel.Admin.Role;
using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.DietVm;
using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Application.Legacy.Extensions;
using Application.Files;
using Application.Dr;
using Application.Dr;
using Domain.Dr;
using Domain.User;
using Domain.User.Permission;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers
{
    [Area(areaName: AreaName.Admin)]
    public class DietController : BaseController
    {
        private readonly IDietService _diet;
        private readonly IMapper _Mapper;
        private readonly DietUseCase _dietUseCase;
        private readonly IFileStorage _fileStorage;

        public DietController(IDietService diet, IMapper mapper, DietUseCase dietUseCase, IFileStorage fileStorage)
        {
            _diet = diet;
            _Mapper = mapper;
            _dietUseCase = dietUseCase;
            _fileStorage = fileStorage;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var diets = await _diet.GetAllAsync();
                return View(diets);
            }
            catch (Exception ex)
            {
                TempData[Error] = "در بارگذاری لیست رژیم‌ها خطایی رخ داد. لطفا بعداً تلاش کنید.";
                // اینجا Optionally لاگ کن ex
                return View(new List<Diet>());
            }
        }

        public IActionResult Add()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int dietId)
        {
            var newStatus = await _diet.ToggleStatusAsync(dietId);
            if (newStatus is null)
                TempData[Error] = "رژیم پیدا نشد یا تغییر وضعیت آن انجام نشد.";
            else
                TempData[Success] = newStatus.Value ? "رژیم فعال شد." : "رژیم غیرفعال شد و سوابق آن حفظ شدند.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(AddDietVm addDietVm)
        {
            if (!ModelState.IsValid)
            {
                return View(addDietVm);
            }
            if (addDietVm.ImageFile == null || addDietVm.ImageFile.Length == 0)
            {
                ModelState.AddModelError("ImageFile", "انتخاب تصویر الزامی است");
                return View(addDietVm);
            }
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(addDietVm.ImageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("ImageFile", "فرمت فایل تصویر مجاز نیست.");
                return View(addDietVm);
            }
            try
            {
                _fileStorage.CheckSize(addDietVm.ImageFile, 1);

            }
            catch
            {
                ModelState.AddModelError("ImageFile", "حجم فایل نمیتواند بیشتر از 1M باشد");
                return View(addDietVm);
            }
       
           

           
            string FIleName, FilePAth = null;
            FIleName = _fileStorage.GetFileName(addDietVm.ImageFile);
     
           var FileResult = _fileStorage.UploadFile(addDietVm.ImageFile, FIleName, "Diet");
            if (!FileResult.Success)
            {
                ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                return View(addDietVm);
            }
              FilePAth=FileResult.FilePath;
            addDietVm.Image = FilePAth;
            var Result = await _diet.InsertAsync(_Mapper.Map<Diet>(addDietVm));
            if (Result)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            _fileStorage.DeleteFile(FilePAth);
            TempData[Error] = ErrorMessage;
            return View(addDietVm);
        }
        public async Task<IActionResult> Edit(int DietId)
        {
            var dite = await _diet.GetDietById(DietId);
            if (dite == null)
                return NotFound();
            return View(_Mapper.Map<EditDietVm>(dite));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditDietVm editvm)
        {
            if (!ModelState.IsValid)
            {
                return View(editvm);
            }
            var Diet =await _diet.GetDietById(editvm.Id);
            var oldimage=Diet.Image;
            if (editvm.ImageFile != null )
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(editvm.ImageFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("ImageFile", "فرمت فایل تصویر مجاز نیست.");
                    return View(editvm);
                }
                try
                {
                    _fileStorage.CheckSize(editvm.ImageFile, 1);

                }
                catch
                {
                    ModelState.AddModelError("ImageFile", "حجم فایل نمیتواند بیشتر از 1M باشد");
                    return View(editvm);
                }

                string FIleName, FilePAth = null;
                FIleName = _fileStorage.GetFileName(editvm.ImageFile);
                var FileResult = _fileStorage.UploadFile(editvm.ImageFile, FIleName, "Diet");
                if (!FileResult.Success)
                {
                    ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                    return View(editvm);
                }
                Diet.Image = FileResult.FilePath;
            }
            Diet.Status=editvm.Status;
            Diet.Name=editvm.Name;
            Diet.Descript=editvm.Descript;
            Diet.Price=editvm.Price;
            Diet.SpecialDescript=editvm.SpecialDescript;
            Diet.Video = editvm.Video;
           




         
        
            var Result = await _diet.UpdateAsync(Diet);
            if (Result)
            {
                if (editvm.ImageFile != null)
                    _fileStorage.DeleteFile(oldimage);
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            if(oldimage!=Diet.Image)
                _fileStorage.DeleteFile(Diet.Image);
            TempData[Error] = ErrorMessage;
            return View(editvm);
        }
        [HttpGet]
        public async Task<IActionResult> DietQuestion(int DietId,bool FirstForm)
        {
            try
            {
                var page = await _dietUseCase.GetQuestionAdminPageAsync(DietId, FirstForm);
                if (page == null)
                {
                    return NotFound();
                }
                ViewBag.Questions = page.Questions;
                var obj = new DietQuestionVm()
                {
                    DietId = DietId,
                    DietName = page.Diet.Name,
                    FirstForm = FirstForm,
                    DietQuestion = page.DietQuestions
                };
                return View(obj);
            }
            catch (Exception ex) {
                TempData[Error] = "در بارگذاری اطلاعات خطایی رخ داد.";
                return RedirectToAction("Index");
            }
        
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DietQuestion(int DietId,List<int> QuestionList,bool FirstForm=false)
        {
            var outcome = await _dietUseCase.UpdateDietQuestionsAsync(DietId, QuestionList, FirstForm);
            if (outcome == DietQuestionUpdateOutcome.Invalid)
            {
                TempData[Error] = "هیچ سوالی انتخاب نشده است.";
                return RedirectToAction("DietQuestion", new { DietId });
            }
            if (outcome == DietQuestionUpdateOutcome.Saved)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            else
            {
                TempData[Error] = ErrorMessage;
                return RedirectToAction("DietQuestion", new { DietId = DietId });
            }

        }
        [HttpGet]
        public async Task<IActionResult> ShowDiet(int DietId,bool FirstForm)
        {
            if (DietId <= 0)
            {
                TempData[Error] = "شناسه رژیم نامعتبر است.";
                return RedirectToAction("Index");
            }

            var form = await _dietUseCase.GetQuestionFormAsync(DietId, FirstForm);
            return form == null ? NotFound() : View(form);

        }

    }
}
