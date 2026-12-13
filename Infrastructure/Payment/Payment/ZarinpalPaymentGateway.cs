using Application.Payment;
using Domain.Payment;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;

namespace Infrastructure.Payment;

public sealed class ZarinpalPaymentGateway : IPaymentGateway
{
    private const string MerchantId = "bb48b37a-7d42-4452-b65f-ccf8aa7a4e21";
    private readonly HttpClient _httpClient;

    public ZarinpalPaymentGateway(HttpClient httpClient) => _httpClient = httpClient;

    public string Name => "Zarinpal";

    public async Task<PaymentFirstResponse> StartAsync(PaymentGatewayRequest request)
    {
        var requestData = new PaymentRequest
        {
            Metadata = new Metadata { Email = request.Email, Mobile = request.Mobile },
            merchant_id = MerchantId,
            amount = request.Amount,
            callback_url = request.CallbackUrl,
            description = request.Description
        };
        var endpoint = request.IsSandbox
            ? "https://sandbox.zarinpal.com/pg/v4/payment/request.json"
            : "https://api.zarinpal.com/pg/v4/payment/request.json";
        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonConvert.SerializeObject(requestData), Encoding.UTF8, "application/json")
        };
        message.Headers.Referrer = new Uri(request.Referrer);
        using var response = await _httpClient.SendAsync(message);
        var content = await response.Content.ReadAsStringAsync();
        dynamic result = JsonConvert.DeserializeObject<dynamic>(content);
        if (result?.data?.code != null)
        {
            var authority = (string)result.data.authority;
            var paymentUrl = request.IsSandbox
                ? "https://sandbox.zarinpal.com/pg/StartPay/"
                : "https://www.zarinpal.com/pg/StartPay/";
            return new PaymentFirstResponse
            {
                data = new PaymentFirstResponse.Data { authority = authority, payment_url = paymentUrl + authority }
            };
        }

        return new PaymentFirstResponse
        {
            Error = new PaymentFirstResponse.Errors
            {
                message = (string?)result?.errors?.message,
                code = (int?)result?.errors?.code ?? -1
            }
        };
    }

    public async Task<PaymentFinalResponse> VerifyAsync(string authority, int amount, string? gatewayReference, bool isSandbox)
    {
        var payload = new { merchant_id = MerchantId, authority, amount };
        var endpoint = isSandbox
            ? "https://sandbox.zarinpal.com/pg/v4/payment/verify.json"
            : "https://api.zarinpal.com/pg/v4/payment/verify.json";
        using var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(endpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonConvert.DeserializeObject<PaymentFinalResponse>(responseContent) ?? new PaymentFinalResponse();
        if (!response.IsSuccessStatusCode)
            return new PaymentFinalResponse { Error = result.Error ?? new PaymentFinalResponse.Errors { code = (int)response.StatusCode } };
        return result;
    }
}
