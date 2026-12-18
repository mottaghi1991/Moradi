using Azure;
using Application.Legacy.Dto.Shop.Address;
using Application.Legacy.Enums;
using Application.Legacy.Extensions;
using Application.Sms;
using Application.Shop;
using Application.Delivery;
using Application.Payment;
using Application.Shop;
using Application.Users;
using Domain;
using Domain.Delivery;
using Domain.Dr;
using Domain.Shop;
using Domain.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebStore.Areas.UserPanel.Controllers;
using WebStore.Base;

namespace DrMoradi.Areas.UserPanel.Controllers
{
    [Area(AreaName.UserPanel)]
    [Authorize]
    public class ShopController : BaseController
    {
        private readonly ICartService _cart;
        private readonly IOrderService _order;
        private readonly IAddressService _address;
        private readonly IProvinceService _province;
        private readonly ILogger<ShopController> _logger;
        private readonly IGetDeliveryPriceUseCase _getDeliveryPrice;
        private readonly IDiscountService _discount;
        private readonly IShopCheckoutUseCase _shopCheckout;
        private readonly IShopPaymentUseCase _shopPayment;

        public ShopController(ICartService cart, IAddressService address, IProvinceService province, ILogger<ShopController> logger, IOrderService order, IGetDeliveryPriceUseCase getDeliveryPrice, IDiscountService discount, IShopCheckoutUseCase shopCheckout, IShopPaymentUseCase shopPayment)
        {
            _cart = cart;
            _address = address;
            _province = province;
            _logger = logger;
            _order = order;
            _getDeliveryPrice = getDeliveryPrice;
            _discount = discount;
            _shopCheckout = shopCheckout;
            _shopPayment = shopPayment;
        }
        public async Task<IActionResult> Index()
        {
            return View(await _order.GetAllOrderByUserId(User.GetUserId()));
        }
        public async Task<IActionResult> orderDetail(int OrderId)
        {

            var order = await _order.GetOrderById(OrderId);



            return View(order);
        }
        [HttpGet]
        public async Task<IActionResult> Invoice()
        {

            var cart = await _cart.GetCartByUserId(User.GetUserId());
            return View(cart); // ویوی فاکتور که با بوت‌استرپ 5 ساختیم
        }
        [HttpGet]
        public async Task<IActionResult> UserAddress()
        {
            var page = await _address.GetUserAddressesPageAsync(User.GetUserId());
            ViewBag.Province = new SelectList(page.Provinces, "Id", "Title");
            GetAddressOfUserVM add = new GetAddressOfUserVM()
            {
                OldAddress = page.Addresses.OldAddress,
                NewAddress = null

            };
            return View(page.Addresses);
        }
        [HttpGet]
        public async Task<IActionResult> AloPeyk()
        {
            var obj = await _address.GetAloPeykAddressOfUser(User.GetUserId());
            return View(obj);

        }
        [HttpGet]
        public IActionResult AddAdressAloPeyk()
        {

            return View();

        }
        [HttpPost]
        public async Task<IActionResult> AddAdressAloPeyk(ShippingAddres addres)
        {
            if (!ModelState.IsValid)
            {
                return View(addres);
            }
            if(addres.Latitude==null)
            {
                TempData[Error] = "مشخصات را وارد نمائید .";
                return View(addres);
            }
            addres.provinceId = 8;
            addres.UserId = User.GetUserId();
            var result = await _address.Add(addres);
            if (result)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("AloPeyk");
            }
            return View(addres);

        }


        public async Task<IActionResult> GetDeliveryPrice([FromBody] AloPeykPriceRequest request)
        {

            try
            {
                // مدل درخواست برای سرویس الوپیک

                // صدا زدن سرویس الوپیک از لایه سرویس
                var priceResult = await _getDeliveryPrice.ExecuteAsync(request);

                if (priceResult == null || priceResult.Status != "success" || priceResult.Object == null)
                {
                    return Json(new
                    {
                        status = "error",
                        message = priceResult?.Message ?? "Failed to get price from AloPeyk."
                    });
                }


                return Json(new
                {
                    status = "success",
                    price = priceResult.Object.Final_Price,  // قیمت نهایی
                    distance = priceResult.Object.Distance,  // فاصله (متر)
                    duration = priceResult.Object.Duration   // مدت (ثانیه)
                    // می‌تونی فیلدهای دیگر هم اضافه کنی در صورت نیاز
                });
            }
            catch (Exception ex)
            {
                // برای عیب‌یابی
                return StatusCode(500, new
                {
                    status = "error",
                    message = ex?.Message ?? "Failed to get price from AloPeyk."
                });
            }
        }
        [HttpPost]
        public async Task<IActionResult> FinalFaktorAlopeyk(int addressId, int price)
        {
            var invoice = await _shopCheckout.GetFinalInvoiceAsync(User.GetUserId(), addressId, price);
            if (invoice == null)
                return NotFound();
            return View(invoice);
        }
        [HttpGet]
        public async Task<IActionResult> FinalFaktor(int AddressId)
        {
            var invoice = await _shopCheckout.GetFinalInvoiceAsync(User.GetUserId(), AddressId);
            if (invoice == null)
                return NotFound();
            return View(invoice);
        }
        [HttpGet]
        public async Task<IActionResult> AddtoOrder(int AddressId,int sendprice,string? code)
        {
            var result = await _shopCheckout.CreateOrderAsync(User.GetUserId(), AddressId, sendprice, code);
            if (result.InvalidAddressOrPrice)
                return NotFound();
            if (result.Order != null)
                return RedirectToAction("StartPaymentShop", new { orderId = result.Order.Id });

            TempData[warning] = "انتقال به فاکتور نهایی با مشکل مواجه شد";
            return RedirectToAction("FinalFaktor", new { addressId = AddressId });
        }

        [HttpGet]
        public async Task<IActionResult> StartPaymentShop(int orderId)
        {
            _logger.LogInformation("شروع فرایند پرداخت برای فروشگاه orderId={orderId}, UserId={UserId}", orderId, User.GetUserId());
            Order? Order = null;
            if (orderId == 0)
            {
                Order = await _order.GetOrderByUserId(User.GetUserId());

            }
            else
            {
                Order = await _order.GetOrderById(orderId);
                if (Order is null || Order.UserId != User.GetUserId() || Order.Status != OrderStatus.Pending)
                    return NotFound();
            }

            if (Order == null)
            {
                _logger.LogError("orderId با شناسه {orderId} یافت نشد. UserId={UserId}", orderId, User.GetUserId());
                TempData[Error] = "اطلاعات رژیم پیدا نشد";
                return RedirectToAction("Index");
            }

            var gateways = await _shopPayment.GetAvailableGatewaysAsync();
            if (gateways.Count == 0)
            {
                TempData[Error] = "در حال حاضر هیچ درگاه پرداختی فعال نیست.";
                return RedirectToAction("Index");
            }
            return View("PaymentStart", new PaymentSelectionPage(Order.Id, gateways));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePaymentShop(int orderId, string gateway)
        {
            var incomingReferrer = Request.Headers["Referer"].ToString();
            var referrer = "https://drmoradi-diet.com/";
            if (Uri.TryCreate(incomingReferrer, UriKind.Absolute, out var referrerUri) &&
                referrerUri.Scheme == Uri.UriSchemeHttps &&
                string.Equals(referrerUri.Host, "drmoradi-diet.com", StringComparison.OrdinalIgnoreCase))
                referrer = referrerUri.GetLeftPart(UriPartial.Authority) + "/";

            var first = await _shopPayment.StartAsync(orderId, User.GetUserId(), User.Identity?.Name, referrer, gateway);
            if (first == null)
            {
                _logger.LogError("Order {OrderId} was not found. UserId={UserId}", orderId, User.GetUserId());
                TempData[Error] = "اطلاعات سفارش پیدا نشد";
                return RedirectToAction("Index");
            }

            if (first.data != null)
            {
                _logger.LogInformation("Initial payment request succeeded. Authority={Authority}, OrderId={OrderId}, UserId={UserId}", first.data.authority, orderId, User.GetUserId());
                return Redirect(first.data.payment_url ?? "https://www.zarinpal.com/pg/StartPay/" + first.data.authority);
            }

            _logger.LogError("Initial payment request failed. OrderId={OrderId}, UserId={UserId}", orderId, User.GetUserId());
            TempData[Error] = "صفحه پرداخت با مشکل مواجه گردیده است";
            return RedirectToAction("Index");
        }
        public IActionResult SendTOBank(string Url)
        {
            _logger.LogInformation("انتقال کاربر {UserId} به درگاه بانکی. URL={Url}", User.GetUserId(), Url);
            return Redirect(Url);
        }
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> verify(string Authority, string Status, string? SaleReferenceId = null)
        {
            _logger.LogInformation("Payment gateway callback. Authority={Authority}, Status={Status}, UserId={UserId}", Authority, Status, User.GetUserId());

            if (Status == "OK")
            {
                var result = await _shopPayment.CompleteAsync(Authority, SaleReferenceId);
                if (result.Order == null)
                {
                    _logger.LogError("No order found for payment authority {Authority}", Authority);
                    TempData[Error] = "پرداخت پیدا نشد";
                }
                else if (result.PaymentSucceeded)
                {
                    if (result.FulfillmentClaimed)
                    {
                        _logger.LogInformation("Shop payment succeeded. OrderId={OrderId}, Authority={Authority}", result.Order.Id, Authority);
                        TempData[Success] = "پرداخت شما با موفقیت انجام شد: " + result.Payment?.data?.ref_id;
                    }
                    else
                    {
                        _logger.LogInformation("Shop payment callback already processed. OrderId={OrderId}, Authority={Authority}", result.Order.Id, Authority);
                        TempData[Success] = "پرداخت شما با موفقیت انجام شد: " + result.Payment?.data?.ref_id;
                    }
                }
                else
                {
                    _logger.LogWarning("Shop payment was not confirmed. OrderId={OrderId}, Authority={Authority}", result.Order.Id, Authority);
                    TempData[Error] = "پرداخت با مشکل مواجه گردیده است";
                }

                return RedirectToAction("Index", "Shop", "UserPanel");
            }

            if (Status == "NOK")
            {
                _logger.LogWarning("Shop payment cancelled or failed. Authority={Authority}", Authority);
                TempData[Error] = "پرداخت با مشکل مواجه گردیده است";
                return RedirectToAction("Index", "Shop", "UserPanel");
            }

            _logger.LogWarning("Unexpected payment status. Status={Status}, Authority={Authority}", Status, Authority);
            TempData[Success] = "از پرداخت شما متشکریم";
            return RedirectToAction("Index", "Shop", "UserPanel");
        }

        [HttpPost]
        [AllowAnonymous]
        [ActionName("verify")]
        public IActionResult VerifyBehpardakht([FromForm] string SaleOrderId, [FromForm] string SaleReferenceId, [FromForm] string ResCode)
        {
            return RedirectToAction("verify", new
            {
                Authority = SaleOrderId,
                Status = ResCode == "0" ? "OK" : "NOK",
                SaleReferenceId
            });
        }
        [HttpPost]
        public async Task<IActionResult> AddCity(AddAdressVm model)
        {
            if (!ModelState.IsValid)
            {

                var errors = new Dictionary<string, string[]>();
                foreach (var entry in ModelState)
                {
                    if (entry.Value.Errors.Count == 0)
                        continue;

                    var messages = new string[entry.Value.Errors.Count];
                    for (var index = 0; index < entry.Value.Errors.Count; index++)
                        messages[index] = entry.Value.Errors[index].ErrorMessage;
                    errors[entry.Key] = messages;
                }

                return Json(new { success = false, errors });
            }
            try
            {
                ShippingAddres obj = new ShippingAddres()
                {
                    UserId = User.GetUserId(),
                    AddressLine = model.AddressLine,
                    PostalCode = model.PostalCode,
                    provinceId = model.provinceId.Value,
                };

                var result = await _address.Add(obj);
                if (result)
                {
                    return Json(new
                    {
                        success = true,
                        newAddress = new
                        {
                            Id = obj.Id,
                            AddressLine = obj.AddressLine,
                            PostalCode = obj.PostalCode
                        }
                    });
                }

                return StatusCode(500, new { success = false, message = "ثبت نشانی انجام نشد؛ لطفاً دوباره تلاش کنید." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add shipping address for user {UserId}", User.GetUserId());
                return StatusCode(500, new { success = false, message = "ثبت نشانی انجام نشد؛ لطفاً دوباره تلاش کنید." });
            }

        }
        [HttpPost]
        public async Task<IActionResult> CheckDiscountCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { success = false, message = "کد تخفیف وارد نشده است" });

            var discount = await _discount.GetDiscountByCode(code.Trim());

            if (discount == null)
                return Json(new { success = false, message = "کد تخفیف نامعتبر یا استفاده شده است" });

            return Json(new
            {
                success = true,
                percent = discount.Percent
            });
        }

    }
}
