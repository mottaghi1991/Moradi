using Application.Shop;
using Application.Shop;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;

namespace DrMoradi.Controllers
{
    [AllowAnonymous]
    public class ShopController : Controller
    {
        private readonly IProductService _product;
        private readonly IProvinceService _province;
        private readonly IGetPublicShopPageUseCase _shopPage;

        public ShopController(IProductService product, IProvinceService province, IGetPublicShopPageUseCase shopPage)
        {
            _product = product;
            _province = province;
            _shopPage = shopPage;
        }

        public async Task<IActionResult> Index(int? categoryId, string sort)
        {
            
            var page = await _shopPage.ExecuteAsync(categoryId, sort);
            ViewBag.Categories = new SelectList(page.Categories, "Id", "CategoryName", categoryId);
            return View(page.Products);
        }
        public async Task<IActionResult> ProductDetail(int ProductId)
        {
            return View(await _product.GetShowProductDetailVmByProductId(ProductId));
        }
       
        [HttpGet]
        public async Task<JsonResult> GetCityByProvinceId(int ProId)
        {
            //  var result = _repoSubSystems.getSubSystemsBySystemCode(SystemId).Select(p => new { ID = p.SystemID, Name = p.Title }).ToList();
            var result = new SelectList(await _province.GetAllCityByProId(ProId),"Id","Title");
            return Json(result);
        }
    }
}
