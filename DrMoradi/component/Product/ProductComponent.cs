using Application.Shop;
using Application.Dr;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DrMoradi.Views.Shared.component.Diet
{
    public class ProductComponent : ViewComponent
    {
        private readonly IProductService _Product;

        public ProductComponent(IProductService product)
        {
            _Product= product;
        }
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var result = await _Product.GetProductsByCategoryAsync(1);
            return View("~/Component/Product/_Product.cshtml", result);
        }
    }
}
