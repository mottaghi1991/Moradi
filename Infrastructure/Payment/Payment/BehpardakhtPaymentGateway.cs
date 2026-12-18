using Application.Payment;
using Domain.Payment;
using Microsoft.Extensions.Configuration;
using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Infrastructure.Payment;

public sealed class BehpardakhtPaymentGateway : IPaymentGateway
{
    private const string Endpoint = "https://bpm.shaparak.ir/pgwchannel/services/pgw";
    private const string ServiceNamespace = "http://interfaces.core.sw.bps.com/";
    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;

    public BehpardakhtPaymentGateway(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _configuration = configuration;
    }

    public string Name => "Behpardakht";
    public string DisplayName => "به‌پرداخت ملت";

    public async Task<PaymentFirstResponse> StartAsync(PaymentGatewayRequest request)
    {
        var saleOrderId = checked(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 100_000L + RandomNumberGenerator.GetInt32(0, 100_000));
        var tehranNow = DateTime.UtcNow.AddHours(3.5);
        var result = await CallAsync("bpPayRequest", new Dictionary<string, string>
        {
            ["terminalId"] = Required("TerminalId"),
            ["userName"] = Required("UserName"),
            ["userPassword"] = Required("UserPassword"),
            ["orderId"] = saleOrderId.ToString(CultureInfo.InvariantCulture),
            ["amount"] = request.Amount.ToString(CultureInfo.InvariantCulture),
            ["localDate"] = tehranNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            ["localTime"] = tehranNow.ToString("HHmmss", CultureInfo.InvariantCulture),
            ["additionalData"] = string.Empty,
            ["callBackUrl"] = request.CallbackUrl,
            ["payerId"] = "0"
        });

        var parts = result.Split(',', 2);
        if (parts.Length != 2 || parts[0] != "0" || string.IsNullOrWhiteSpace(parts[1]))
            return new PaymentFirstResponse { Error = new PaymentFirstResponse.Errors { code = ParseCode(parts[0]), message = $"درخواست پرداخت به‌پرداخت ملت ناموفق بود (کد {result})." } };

        var callbackRoot = new Uri(request.CallbackUrl).GetLeftPart(UriPartial.Authority);
        return new PaymentFirstResponse
        {
            data = new PaymentFirstResponse.Data
            {
                authority = saleOrderId.ToString(CultureInfo.InvariantCulture),
                payment_url = $"{callbackRoot}/UserPanel/Payment/Behpardakht?refId={Uri.EscapeDataString(parts[1])}"
            }
        };
    }

    public async Task<PaymentFinalResponse> VerifyAsync(string authority, int amount, string? gatewayReference, bool isSandbox)
    {
        if (!long.TryParse(authority, NumberStyles.None, CultureInfo.InvariantCulture, out var saleOrderId) ||
            !long.TryParse(gatewayReference, NumberStyles.None, CultureInfo.InvariantCulture, out var saleReferenceId))
            return new PaymentFinalResponse { Error = new PaymentFinalResponse.Errors { code = -1, message = "اطلاعات بازگشتی درگاه معتبر نیست." } };

        var credentials = new Dictionary<string, string>
        {
            ["terminalId"] = Required("TerminalId"),
            ["userName"] = Required("UserName"),
            ["userPassword"] = Required("UserPassword"),
            ["orderId"] = saleOrderId.ToString(CultureInfo.InvariantCulture),
            ["saleOrderId"] = saleOrderId.ToString(CultureInfo.InvariantCulture),
            ["saleReferenceId"] = saleReferenceId.ToString(CultureInfo.InvariantCulture)
        };

        var verifyCode = ParseCode(await CallAsync("bpVerifyRequest", credentials));
        if (verifyCode is not (0 or 43))
            return new PaymentFinalResponse { Error = new PaymentFinalResponse.Errors { code = verifyCode } };

        var settleCode = ParseCode(await CallAsync("bpSettleRequest", credentials));
        if (settleCode is not (0 or 45))
            return new PaymentFinalResponse { Error = new PaymentFinalResponse.Errors { code = settleCode } };

        return new PaymentFinalResponse
        {
            data = new PaymentFinalResponse.Data
            {
                code = 100,
                ref_id = saleReferenceId.ToString(CultureInfo.InvariantCulture)
            }
        };
    }

    private async Task<string> CallAsync(string operation, IReadOnlyDictionary<string, string> fields)
    {
        XNamespace soap = "http://schemas.xmlsoap.org/soap/envelope/";
        XNamespace service = ServiceNamespace;
        var body = new XElement(service + operation, fields.Select(field => new XElement(field.Key, field.Value)));
        var envelope = new XDocument(new XElement(soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soap", soap), new XElement(soap + "Body", body)));
        using var content = new StringContent(envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml");
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = content };
        request.Headers.TryAddWithoutValidation("SOAPAction", "\"\"");
        using var response = await _http.SendAsync(request);
        var responseXml = XDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!response.IsSuccessStatusCode)
        {
            var faultCode = responseXml.Descendants().FirstOrDefault(element => element.Name.LocalName == "faultcode")?.Value;
            var faultMessage = responseXml.Descendants().FirstOrDefault(element => element.Name.LocalName == "faultstring")?.Value;
            foreach (var name in new[] { "terminalId", "userName", "userPassword" })
                if (fields.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value))
                    faultMessage = faultMessage?.Replace(value, "[redacted]", StringComparison.Ordinal);
            throw new InvalidOperationException($"خطای وب‌سرویس به‌پرداخت در {operation}: HTTP {(int)response.StatusCode}, SOAP {faultCode}: {faultMessage}");
        }
        response.EnsureSuccessStatusCode();
        var responseBody = responseXml.Descendants().FirstOrDefault(element => element.Name.LocalName == operation + "Response");
        var result = responseBody?.Elements().FirstOrDefault(element => element.Name.LocalName is "return" || element.Name.LocalName == operation + "Result");
        return result?.Value ?? throw new InvalidOperationException("پاسخ وب‌سرویس به‌پرداخت ملت معتبر نیست.");
    }

    private string Required(string name) =>
        _configuration[$"Behpardakht:{name}"] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"تنظیم Behpardakht:{name} روی سرور موجود نیست.");

    private static int ParseCode(string value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code) ? code : -1;
}
