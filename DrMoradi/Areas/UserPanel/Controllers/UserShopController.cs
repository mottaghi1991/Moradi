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
        private readonly ICartItemService _cartItems;
        private readonly ICartService _cart;
        private readonly ILogger<UserShopController> _logger;
        public UserShopController(ICartService cart, ICartItemService cartItems, ILogger<UserShopController> logger)
        {
            _cart = cart;
            _cartItems = cartItems;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult> Add([FromBody] CartItemDto model)
        {
            if (model == null || model.ProductId <= 0 || model.Quantity <= 0)
                return BadRequest("اطلاعات نامعتبر");

            try
            {
                var result = await _cart.AddCartItemAsync(User.GetUserId(), model.ProductId, model.Quantity);
                return result.Outcome switch
                {
                    CartAddOutcome.InvalidProduct or CartAddOutcome.OutOfStock => BadRequest("این محصول در حال حاضر موجود نیست."),
                    CartAddOutcome.QuantityExceedsStock => BadRequest($"حداکثر موجودی این محصول {result.Stock} عدد است."),
                    CartAddOutcome.Failed => StatusCode(StatusCodes.Status500InternalServerError, new { success = false, message = "افزودن کالا به سبد خرید انجام نشد؛ لطفاً دوباره تلاش کنید." }),
                    _ => Ok(result.Cart)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add product {ProductId} to cart for user {UserId}", model.ProductId, User.GetUserId());
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, message = "افزودن کالا به سبد خرید انجام نشد؛ لطفاً دوباره تلاش کنید." });
            }
        }
        [HttpPost]
        public async Task<IActionResult> MergeCart([FromBody] List<CartItemDto> guestCart)
        {
            if (guestCart == null || guestCart.Count == 0)
                return BadRequest(new { success = false, message = "سبد مهمان خالی است" });

            try
            {
                await _cart.MergeGuestCartAsync(User.GetUserId(), guestCart);
                return Ok(new { success = true, message = "سبد مهمان با موفقیت منتقل شد" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to merge guest cart for user {UserId}", User.GetUserId());
                return StatusCode(500, new { success = false, message = "انتقال سبد خرید انجام نشد؛ می‌توانید بعداً دوباره تلاش کنید." });
            }
        }
        [HttpPost()]
        public async Task<IActionResult> Remove(int productId)
        {
            try
            {
                var userId = User.GetUserId();
                var removed = await _cartItems.RemoveFromCartAsync(userId, productId);
                if (!removed)
                    return BadRequest(new { message = "محصول پیدا نشد یا حذف انجام نشد." });

                return Ok(await _cart.GetDisplayItemsAsync(userId, useActiveBatchPrice: false));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove product {ProductId} from cart for user {UserId}", productId, User.GetUserId());
                return StatusCode(500, new { success = false, message = "حذف کالا از سبد خرید انجام نشد؛ لطفاً دوباره تلاش کنید." });
            }
        }
        [HttpGet()]
        public async Task<IActionResult> GetCart()
        {
            try
            {
                return Ok(await _cart.GetDisplayItemsAsync(User.GetUserId(), useActiveBatchPrice: true));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load cart for user {UserId}", User.GetUserId());
                return StatusCode(500, new { success = false, message = "بارگذاری سبد خرید انجام نشد؛ لطفاً صفحه را تازه کنید." });
            }
        }
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] CartItemDto model)
        {
            if (model == null || model.ProductId <= 0 || model.Quantity <= 0)
                return Json(new { success = false, message = "درخواست نامعتبر است." });

            var result = await _cart.UpdateQuantityAsync(User.GetUserId(), model.ProductId, model.Quantity);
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
