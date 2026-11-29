using Application.Legacy.Dto.Shop.CartDto;
using Application.Legacy.Extensions;
using Application.Shop;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebStore.Base;

namespace DrMoradi.Areas.UserPanel.Controllers
{
    [Area(AreaName.UserPanel)]
    //[AllowAnonymous]
    [Authorize]
    public class UserShopController : BaseController
    {
        private readonly ICartUseCase _cartUseCase;
        public UserShopController(ICartUseCase cartUseCase)
        {
            _cartUseCase = cartUseCase;
        }

        [HttpPost]
        public async Task<ActionResult> Add([FromBody] CartItemDto model)
        {
            if (model == null || model.ProductId <= 0 || model.Quantity <= 0)
                return BadRequest("اطلاعات نامعتبر");

            try
            {
                var result = await _cartUseCase.AddAsync(User.GetUserId(), model.ProductId, model.Quantity);
                return result.Outcome switch
                {
                    CartAddOutcome.InvalidProduct or CartAddOutcome.OutOfStock => BadRequest("این محصول در حال حاضر موجود نیست."),
                    CartAddOutcome.QuantityExceedsStock => BadRequest($"حداکثر موجودی این محصول {result.Stock} عدد است."),
                    CartAddOutcome.Failed => StatusCode(StatusCodes.Status500InternalServerError),
                    _ => Ok(result.Cart)
                };
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
        [HttpPost]
        public async Task<IActionResult> MergeCart([FromBody] List<CartItemDto> guestCart)
        {
            if (guestCart == null || guestCart.Count == 0)
                return BadRequest(new { success = false, message = "سبد مهمان خالی است" });

            await _cartUseCase.MergeGuestCartAsync(User.GetUserId(), guestCart);
            return Ok(new { success = true, message = "سبد مهمان با موفقیت منتقل شد" });
        }
        [HttpPost()]
        public async Task<IActionResult> Remove(int productId)
        {
            try
            {
                var userId = User.GetUserId();
                var removed = await _cartUseCase.RemoveAsync(userId, productId);
                if (!removed)
                    return BadRequest(new { message = "محصول پیدا نشد یا حذف انجام نشد." });

                return Ok(await _cartUseCase.GetDisplayItemsAsync(userId, useActiveBatchPrice: false));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "خطای داخلی سرور", detail = ex.Message });
            }
        }
        [HttpGet()]
        public async Task<IActionResult> GetCart()
        {
            try
            {
                return Ok(await _cartUseCase.GetDisplayItemsAsync(User.GetUserId(), useActiveBatchPrice: true));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "خطای داخلی سرور", detail = ex.Message });
            }
        }
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] CartItemDto model)
        {
            if (model == null || model.ProductId <= 0 || model.Quantity <= 0)
                return Json(new { success = false, message = "درخواست نامعتبر است." });

            var result = await _cartUseCase.UpdateQuantityAsync(User.GetUserId(), model.ProductId, model.Quantity);
            return result switch
            {
                CartQuantityOutcome.CartNotFound => Json(new { success = false, message = "سبد خرید فعال یافت نشد." }),
                CartQuantityOutcome.ItemNotFound => Json(new { success = false, message = "این محصول در سبد شما نیست." }),
                CartQuantityOutcome.NoActiveBatch => Json(new { success = false, message = "هیچ سری خرید فعالی برای این محصول وجود ندارد." }),
                CartQuantityOutcome.OutOfStock => Json(new { success = false, message = "موجودی کالا به پایان رسیده است." }),
                CartQuantityOutcome.QuantityExceedsStock => Json(new { success = false, message = "تعداد درخواستی بیش از موجودی است." }),
                _ => Json(new { success = true, message = "تعداد کالا با موفقیت به‌روزرسانی شد." })
            };
        }

    }
}
