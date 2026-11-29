using Application.Legacy.Dto.Shop.Order;
using Application.Legacy.Extensions;
using Application.Shop;
using Domain;
using Domain.Shop;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers
{
    [Area(AreaName.Admin)]
    public class ShopController : BaseController
    {
        private readonly IOrder _order;
        private readonly IShipOrderUseCase _shipOrder;
        private readonly ICreateAloPeykOrderUseCase _createAloPeykOrder;

        public ShopController(IOrder order, IShipOrderUseCase shipOrder, ICreateAloPeykOrderUseCase createAloPeykOrder)
        {
            _order = order;
            _shipOrder = shipOrder;
            _createAloPeykOrder = createAloPeykOrder;
        }

        public async Task<IActionResult> Index(int? userId, string fullName, string mobile, string paymentStatus , int pageNumber = 1, int pageSize = 5)
        {
            string paymentStatusFilter = paymentStatus;
            if (string.Equals(paymentStatus, "all", StringComparison.OrdinalIgnoreCase))
            {
                paymentStatusFilter = null;
            }

            var result = await _order.GetPagedOrdersAsync(
            userId,           // همون ورودی کاربر
            paymentStatus,    // بعد از تبدیل "all" به null
            fullName,         // همون ورودی
            mobile,           // همون ورودی
            pageNumber,
            pageSize
        );
            result.paymentStatus = paymentStatus;
            return View(result);




            //var result = await _order.GetPagedOrdersAsync(pageNumber: pageNumber, pageSize: 20, userName: fullName, paymentType: Domain.OrderStatus.Paid);
            //return View(result);


        }

        public async Task<IActionResult> createAlopeyk(int OrderId)
        {
            var result = await _createAloPeykOrder.Execute(OrderId);
            if (result == null)
                return NotFound();
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> OrderDetail(int OrderId)
        {
            return View(await _order.GetOrderById(OrderId));
        }
        public async Task<IActionResult> SendPostOrder(int Orderid)
        {
            var obj =await _order.GetOrderById(Orderid);
            if(obj==null)
            {
                return NotFound();
            }
            return View(new OrderSendPostVm()
            {
                Id = Orderid,
                PostIdentity = obj.PostIdentity,
                SendDate = obj.SendDate?.ToPersian() ?? ""
            });
        }
        [HttpPost]
        public async Task<IActionResult> SendPostOrder(OrderSendPostVm postVm)
        {
            
            if (!ModelState.IsValid)
            {
                return View(postVm);
            }
            var result = await _shipOrder.Execute(postVm.Id, postVm.SendDate.ToMiladi(), postVm.PostIdentity);
            if (result.Outcome == ShipOrderOutcome.NotFound)
                return NotFound();
            if(result.Outcome == ShipOrderOutcome.Updated)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            TempData[Error] = ErrorMessage;
            return View(postVm);
        }
        public async Task<IActionResult> Deliverd(int OrderId)
        {
            var result = await _shipOrder.MarkDelivered(OrderId);
            if (result.Outcome == ShipOrderOutcome.NotFound)
                return NotFound();
            if (result.Outcome == ShipOrderOutcome.InvalidStatus)
            {
                TempData[Error] = "بسته ارسال نگردیده است";
                return RedirectToAction("SendPostOrder", new { Orderid = OrderId });
            }
            if (result.Outcome == ShipOrderOutcome.Updated)
            {
                TempData[Success] = SuccessMessage;
                return RedirectToAction("Index");
            }
            TempData[Error] = ErrorMessage;
            return RedirectToAction("SendPostOrder", new { Orderid = OrderId });
        }
    }
}
