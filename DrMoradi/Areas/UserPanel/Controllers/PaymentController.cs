using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DrMoradi.Areas.UserPanel.Controllers;

[Area("UserPanel")]
[AllowAnonymous]
public sealed class PaymentController : Controller
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Behpardakht(string refId)
    {
        if (string.IsNullOrWhiteSpace(refId) || refId.Length > 100)
            return BadRequest();

        var encodedRefId = HtmlEncoder.Default.Encode(refId);
        var html = $"<!doctype html><html lang=\"fa\"><meta charset=\"utf-8\"><title>انتقال به درگاه پرداخت</title>" +
                   $"<body><form id=\"payment\" method=\"post\" action=\"https://bpm.shaparak.ir/pgwchannel/startpay.mellat\">" +
                   $"<input type=\"hidden\" name=\"RefId\" value=\"{encodedRefId}\"></form>" +
                   "<p>در حال انتقال به درگاه پرداخت…</p><script>document.getElementById('payment').submit();</script>" +
                   "<noscript><button form=\"payment\">ادامه به درگاه پرداخت</button></noscript></body></html>";
        return Content(html, "text/html; charset=utf-8");
    }
}
