using Application.Legacy.Enums;
using Application.Dr;
using Application.Payment;
using Application.Shop;
using Domain;
using Domain.Dr;
using Domain.Payment;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Payment
{
    public class PaymentServices : IPayment
    {
        private readonly HttpClient _httpClient;
        private readonly IUserDietService _userDiet;
        private readonly IOrderService _Order;
        private readonly MyContext _context;
        private readonly Application.MainPage.ISiteSettingsService _settings;
        private readonly string _merchantId = "bb48b37a-7d42-4452-b65f-ccf8aa7a4e21";

        public PaymentServices(HttpClient httpClient, IUserDietService userDiet, IOrderService order,
            MyContext context, Application.MainPage.ISiteSettingsService settings)
        {
            _httpClient = httpClient;
            _userDiet = userDiet;
            _Order = order;
            _context = context;
            _settings = settings;
        }

        public async Task<PaymentFirstResponse> FirstRequestPayment(int userDietId, int amount, string callbackUrl, string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer)
        {
            var activeGateway = (await _settings.GetAsync()).ActivePaymentGateway;
            if (!string.Equals(activeGateway, "Zarinpal", StringComparison.OrdinalIgnoreCase))
                return new PaymentFirstResponse { Error = new PaymentFirstResponse.Errors { code = -1, message = "درگاه پرداخت فعال پیکربندی نشده است." } };
            if (!Uri.TryCreate(referrer, UriKind.Absolute, out var referrerUri) ||
                referrerUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(referrerUri.Host, "drmoradi-diet.com", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("درخواست پرداخت باید از دامنه اصلی سایت آغاز شود.");
            }

            var paymentReferrer = new Uri(referrerUri.GetLeftPart(UriPartial.Authority) + "/");
            var requestData = new PaymentRequest()
            {
                Metadata = new Metadata()
                {
                    Email = email,
                    Mobile = mobile
                },
                merchant_id = _merchantId,
                amount = amount,
                callback_url = callbackUrl,
                description = description,


            };

            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var endpoint = IsSanbox
                ? "https://sandbox.zarinpal.com/pg/v4/payment/request.json"
                : "https://api.zarinpal.com/pg/v4/payment/request.json";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = content
            };
            request.Headers.Referrer = paymentReferrer;
            var response = await _httpClient.SendAsync(request);
            var result = await response.Content.ReadAsStringAsync();

            dynamic FInalresult = JsonConvert.DeserializeObject<dynamic>(result);
            if (FInalresult.data.code != null)
            {
                if (type == StoreType.Diet)
                    await _userDiet.UpdateToFirstPay(userDietId, (string)FInalresult.data.authority);
                if (type == StoreType.Shop)
                    await _Order.UpdateToFirstPay(userDietId, (string)FInalresult.data.authority);
                var authority = (string)FInalresult.data.authority;
                _context.PaymentTransactions.Add(new PaymentTransaction
                {
                    OrderType = type == StoreType.Diet ? PaymentOrderType.Diet : PaymentOrderType.Shop,
                    OrderId = userDietId,
                    Gateway = "Zarinpal",
                    Amount = amount,
                    GatewayToken = authority,
                    Status = PaymentTransactionStatus.Pending,
                    CreatedAtUtc = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
                return new PaymentFirstResponse
                {
                    data = new PaymentFirstResponse.Data
                    {
                        authority = authority,
                        payment_url = (IsSanbox ? "https://sandbox.zarinpal.com/pg/StartPay/" : "https://www.zarinpal.com/pg/StartPay/") + authority
                    }

                };
            }
            else
            {

                return new PaymentFirstResponse
                {
                    Error = new PaymentFirstResponse.Errors
                    {
                        message = FInalresult.errors.message,
                        code = FInalresult.errors.code,

                    },

                };
            }

            throw new Exception("خطا در ارتباط با درگاه پرداخت");
        }

        public async Task<PaymentFinalResponse> VerifyPayment(string authority, int amount,StoreType type, bool IsSanbox)
        {
            var transaction = await _context.PaymentTransactions.SingleOrDefaultAsync(item => item.GatewayToken == authority);
            // Transactions created before multi-gateway support have no transaction row and remain Zarinpal payments.
            if (transaction != null && !string.Equals(transaction.Gateway, "Zarinpal", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("درگاه این تراکنش در این نسخه پیکربندی نشده است.");
            var requestData = new
            {
                merchant_id = _merchantId,
                authority = authority,
                amount = amount 
            };
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = new HttpResponseMessage();
            if (IsSanbox)
            {
                 response = await _httpClient.PostAsync("https://sandbox.zarinpal.com/pg/v4/payment/verify.json", content);
            }
            else
            {
             response = await _httpClient.PostAsync("https://api.zarinpal.com/pg/v4/payment/verify.json", content);

            }
            var responseContent = await response.Content.ReadAsStringAsync();
            dynamic result = JsonConvert.DeserializeObject<PaymentFinalResponse>(responseContent);

            if (result.data.code == 100 || result.data.code == 101)
            {
                var updateresult=false;
                if (type == StoreType.Diet)
                {
                    updateresult = await _userDiet.TryMarkPaid(
                        authority,
                        amount,
                        (string)result.data.ref_id,
                        DateTime.UtcNow);
                    result.FulfillmentClaimed = updateresult;
                    if (transaction != null && updateresult)
                    {
                        transaction.Status = PaymentTransactionStatus.Verified;
                        transaction.ReferenceId = (string)result.data.ref_id;
                        transaction.VerifiedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }
                }
                if (type == StoreType.Shop)
                {
                    updateresult = await _Order.TryMarkPaid(
                        authority,
                        amount,
                        (string)result.data.ref_id,
                        DateTime.UtcNow);
                    result.FulfillmentClaimed = updateresult;
                    if (transaction != null && updateresult)
                    {
                        transaction.Status = PaymentTransactionStatus.Verified;
                        transaction.ReferenceId = (string)result.data.ref_id;
                        transaction.VerifiedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }
                }
                    if (updateresult)
                    return result;
                else
                    return result;
            }
            else
            {

                return result;
            }
        }
    }
}
