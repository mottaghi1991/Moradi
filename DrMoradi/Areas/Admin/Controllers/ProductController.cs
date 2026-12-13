using AutoMapper;
using Application.Legacy.Dto.Shop.Batch;
using Application.Legacy.Dto.Shop.ProductDto;
using Application.Legacy.Dto.ViewModel.Admin.Role;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Application.Legacy.Dto.ViewModel.Store.ProductImageDto;
using Application.Legacy.Extensions;
using Application.Files;
using Application.Shop;
using Application.Shop;
using Domain.Shop;
using Domain.User.Permission;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers
{
    [Area(areaName:AreaName.Admin)]
    
    public class ProductController : BaseController
    {

    
        private readonly IProductService _Product;
        private readonly ICategoryService _category;
        private readonly IMapper _mapper;
        private readonly IFileStorage _fileStorage;
        private readonly IReplaceProductCategoriesUseCase _replaceProductCategories;

        public ProductController(IProductService product, ICategoryService category, IMapper mapper, IFileStorage fileStorage,
            IReplaceProductCategoriesUseCase replaceProductCategories)
        {
            _Product = product;
            _mapper = mapper;
            _category = category;
            _fileStorage = fileStorage;
            _replaceProductCategories = replaceProductCategories;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _Product.GetAll());
        }
        public async Task<IActionResult> Create()
        {
            ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName");
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(ProductAddVM addVM)
        {
            if(!ModelState.IsValid)
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName",addVM.CategoryId);
                return View(addVM);
            }
            if (addVM.ImageFile == null || addVM.ImageFile.Length == 0)
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", addVM.CategoryId);

                ModelState.AddModelError("ImageFile", "انتخاب تصویر الزامی است");
                return View(addVM);
            }
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(addVM.ImageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", addVM.CategoryId);

                ModelState.AddModelError("ImageFile", "فرمت فایل تصویر مجاز نیست.");
                return View(addVM);
            }
            try
            {
                _fileStorage.CheckSize(addVM.ImageFile, 1);

            }
            catch
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", addVM.CategoryId);
                ModelState.AddModelError("ImageFile", "حجم فایل نمیتواند بیشتر از 1M باشد");
                return View(addVM);
            }
            string FIleName;
            FIleName = _fileStorage.GetFileName(addVM.ImageFile);

            var FileResult = _fileStorage.UploadFile(addVM.ImageFile, FIleName, "Product");
            if (!FileResult.Success)
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", addVM.CategoryId);

                ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                return View(addVM);
            }
            addVM.ImageUrl = FileResult.FilePath;
            var result =await _Product.Insert(_mapper.Map<Product>(addVM));
            if (result != null)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            else
            {
                TempData[Error] = ErrorMessage;
                _fileStorage.DeleteFile(FileResult.FilePath);
                return RedirectToAction("Index");
            }
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int ProductId)
        {
            var product =await _Product.GetProductById(ProductId);
            if(product==null)
            {
                return NotFound();
            }
            ViewBag.subcategory = new SelectList(await _category. GetAllCategory(), "Id", "CategoryName");

            return View(_mapper.Map<ProductEditVm>(product));
        }
        [HttpPost]
        public async Task<IActionResult> Edit(ProductEditVm editVm)
        {
            Product result;
            if (!ModelState.IsValid)
            {
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", editVm.CategoryId);
                return View(editVm);
            }
            var oldproduct =await _Product.GetProductById(editVm.Id);
            if (oldproduct == null)
                return NotFound();
            var oldImageUrl = oldproduct.ImageUrl;
            string? newImageUrl = null;
            if (editVm.ImageFile != null)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(editVm.ImageFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                {
                    ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName");
                    ModelState.AddModelError("ImageFile", "فرمت فایل تصویر مجاز نیست.");
                    return View(editVm);
                }
                try
                {
                    _fileStorage.CheckSize(editVm.ImageFile, 1);

                }
                catch
                {
                    ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName");
                    ModelState.AddModelError("ImageFile", "حجم فایل نمیتواند بیشتر از 1M باشد");
                    return View(editVm);
                }

                string FIleName, FilePAth = null;
                FIleName = _fileStorage.GetFileName(editVm.ImageFile);
                var FileResult = _fileStorage.UploadFile(editVm.ImageFile, FIleName, "Product");
                if (!FileResult.Success)
                {
                    ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", editVm.CategoryId);
                    ModelState.AddModelError("ImageFile", "بارگذازی فایل با مشکل مواجه گردید");
                    return View(editVm);
                }
                newImageUrl = FileResult.FilePath;
            }

          
            oldproduct.ProductName = editVm.ProductName;
            oldproduct.Attrib = editVm.Attrib;
            oldproduct.Weight = editVm.Weight;
            oldproduct.IsDeleted = editVm.IsDeleted;
            oldproduct.Video = editVm.Video;
            oldproduct.ImageUrl = newImageUrl ?? oldImageUrl;
            result = await _Product.Update(oldproduct);
            if (result != null)
            {
                if (newImageUrl != null && !string.IsNullOrWhiteSpace(oldImageUrl))
                    _fileStorage.DeleteFile(oldImageUrl);
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            else {
                if (newImageUrl != null)
                    _fileStorage.DeleteFile(newImageUrl);
                TempData[Error] = ErrorMessage;
                ViewBag.subcategory = new SelectList(await _category.GetAllCategory(), "Id", "CategoryName", editVm.CategoryId);
                return View(editVm);
            }
        }
        public async Task<IActionResult> ProductImageList(int ProductId)
        {
            var product=await _Product.GetProductById(ProductId);
            if (product == null) { 
                return NotFound();
            }

            return View(new ProductImageListVM()
            {
                ProductId = ProductId,
                ProductName=product.ProductName,
                productImages=await _Product.GetProductImagesAsync(ProductId)
            });
        }
        [HttpPost]
        public async Task<IActionResult> CreateImage(int ProductId,IUploadedFile ProductImage)
        {
            if(ProductImage==null)
            {
                TempData[Error] = "تصویر بارگذاری نگردیده است";
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(ProductImage.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                TempData[Error] = "فرمت فایل تصویر مجاز نیست.";
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }
            try
            {
                _fileStorage.CheckSize(ProductImage, 1);

            }
            catch
            {
                TempData[Error] = "حجم فایل نمیتواند بیشتر از 1M باشد.";
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }
            var product = _Product.GetProductById(ProductId);
            if(product==null)   
            {
                return NotFound();
            }
            string FIleName;
            FIleName = _fileStorage.GetFileName(ProductImage);
            var FileResult = _fileStorage.UploadFile(ProductImage, FIleName, "Product/ProductImage");
            if (!FileResult.Success)
            {
                TempData[Error] = "بارگذازی فایل با مشکل مواجه گردید";
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }
            
            var result =await _Product.InsertImage(new ProductImage()
            {
                ProductId = ProductId,
                ImageUrl = FileResult.FilePath
            });
            if (result != null)
            {
               
                TempData[Success] = SuccessMessage;
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }
            else
            {
                _fileStorage.DeleteFile(FileResult.FilePath);
                TempData[Error] = ErrorMessage;
                return RedirectToAction("ProductImageList", new { ProductId = ProductId });
            }

        }

        public async Task<IActionResult> DeleteImage(int ProductImageId)
        {
            var product =await _Product.GetProductImageById(ProductImageId);
            if (product == null)
            {
                return NotFound();
            }
            try
            {
                _fileStorage.DeleteFile(product.ImageUrl);
               await _Product.DeleteImage(ProductImageId);
                TempData[Success] = SuccessMessage;
                return RedirectToAction("ProductImageList", new { ProductId = product.ProductId });
            }
            catch
            {
                TempData[Error] = ErrorMessage;
                return RedirectToAction("ProductImageList", new { ProductId = product.ProductId });
            }
         
          
      
        }
        public async Task<IActionResult> ListBatch(int ProductId)
        {
            var obj = await _Product.GetProductById(ProductId);
            if (obj == null)
            {
                return NotFound();
            }

            return View( new BatchListVm()
            {
                ProductId = ProductId,
                ProductName = obj.ProductName,
                Batches = await _Product.GetBatchesForProductAsync(ProductId)
            });
        }
        public async Task<IActionResult> AddBatch(int ProductId)
        {
            var obj = await _Product.GetProductById(ProductId);
            if (obj==null)
            {
                return NotFound();
            }
            return View(new BatchAddVM()
            {
                ProductID = ProductId
            });
        }
        [HttpPost]
        public async Task<IActionResult> AddBatch(BatchAddVM productBatch)
        {
            if (!ModelState.IsValid)
            {
                return View(productBatch);

            }

            productBatch.CreateDate = productBatch.CreateDate.ToMiladi().ToString();
            var result = await _Product.InsertBatchAsync(_mapper.Map<ProductBatch>(productBatch));
            if (result)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("ListBatch", new { ProductId = productBatch.ProductID });
            }
            else
            {
                TempData[Error] = ErrorMessage;
                return View(productBatch);
            }
        }
        public async Task<IActionResult> EditBatch(int BatchId)
        {
            var obj = await _Product.GetProductBatchById(BatchId);
            if (obj == null)
            {
                return NotFound();
            }

            var vm = _mapper.Map<BatchAddVM>(obj);
            vm.CreateDate =obj.CreateDate.ToPersian();
            return View(vm);
        }
        [HttpPost]
        public async Task<IActionResult> EditBatch(BatchAddVM batch)
        {
            if (!ModelState.IsValid)
            {
                return View(batch);

            }

            batch.CreateDate = batch.CreateDate.ToMiladi().ToString();
            var result = await _Product.UpdateBatchAsync(_mapper.Map<ProductBatch>(batch));
            if (result)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("ListBatch", new { ProductId = batch.ProductID });
            }
            else
            {
                TempData[Error] = ErrorMessage;
                return View(batch);
            }
        }
        [HttpGet]
        public async Task<IActionResult> ProductCategory(int ProductId)
        {

            var Product = await _Product.GetProductById(ProductId);
            if (Product == null)
            {
                return BadRequest();
            }
            ViewBag.Category = await _category.GetAllByActive(true);
            var obj = new EditProductCategoryVm()
            {
                ProductId = ProductId,
                ProductName = Product.ProductName,
                SelectCategory = await _category.GetCateoryOfProduct(ProductId)
            };
            return View(obj);


     
       
        }
        [HttpPost]
        public async Task<IActionResult> ProductCategory(List<int> CategoryList, int ProductId)
        {
            var saved = await _replaceProductCategories.ExecuteAsync(ProductId, CategoryList ?? new List<int>());
            if (saved)
            {
                TempData["Success"] = "عملیات با موفقیت انجام گردید";
                return RedirectToAction("Index", "Product");
            }

            TempData["Error"] = "خطایی رخ داده است";
            return RedirectToAction("ProductCategory", new { ProductId });
        }
        [HttpGet]
        public async Task<IActionResult> Delete(int ProductId)
        {
            var deleteResult = await _Product.DeleteProductAsync(ProductId);
            if (deleteResult == null)
                return NotFound();
            if (deleteResult.Value)
            {
                TempData["Success"] = "عملیات با موفقیت انجام گردید";
                return RedirectToAction("Index");
            }
            else
            {
                TempData["Error"] = "خطایی رخ داده است";
                return RedirectToAction("Index");
            }

        }
    }
}
