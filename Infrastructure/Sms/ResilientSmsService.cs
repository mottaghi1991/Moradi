using Application.Sms;
using Domain.SMS;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Sms;

public sealed class ResilientSmsService : ISms
{
    private readonly ISms _inner;
    private readonly ILogger<ResilientSmsService> _logger;

    public ResilientSmsService(ISms inner, ILogger<ResilientSmsService> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    private async Task<SmsResponse> SendSafely(string operation, string mobile, Func<Task<SmsResponse>> send)
    {
        try
        {
            var response = await send();
            if (response == null || response.Status >= 400)
                _logger.LogError("SMS operation {Operation} failed for {Mobile}. Provider status: {Status}", operation, mobile, response?.Status);
            return response ?? new SmsResponse { Status = 500, Message = "SMS provider returned no response." };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS operation {Operation} threw for {Mobile}; continuing without SMS", operation, mobile);
            return new SmsResponse { Status = 500, Message = "SMS provider is unavailable." };
        }
    }

    public Task<SmsResponse> SendSms(string mobile, int TemplateId, string code) =>
        SendSafely(nameof(SendSms), mobile, () => _inner.SendSms(mobile, TemplateId, code));
    public Task<SmsResponse> PaymentSucess(string mobile, int TemplateId, string code) =>
        SendSafely(nameof(PaymentSucess), mobile, () => _inner.PaymentSucess(mobile, TemplateId, code));
    public Task<SmsResponse> AdminAlarm(string mobile, int TemplateId, string UserDietId, string UserName) =>
        SendSafely(nameof(AdminAlarm), mobile, () => _inner.AdminAlarm(mobile, TemplateId, UserDietId, UserName));
    public Task<SmsResponse> AdminAlarmProduct(string mobile, int TemplateId, string OrderId, string UserName) =>
        SendSafely(nameof(AdminAlarmProduct), mobile, () => _inner.AdminAlarmProduct(mobile, TemplateId, OrderId, UserName));
    public Task<SmsResponse> UserAlarm(string mobile, int TemplateId, string code) =>
        SendSafely(nameof(UserAlarm), mobile, () => _inner.UserAlarm(mobile, TemplateId, code));
    public Task<SmsResponse> PaymentSucessProductPost(string mobile, int TemplateId, string code, string UserName, string RefId) =>
        SendSafely(nameof(PaymentSucessProductPost), mobile, () => _inner.PaymentSucessProductPost(mobile, TemplateId, code, UserName, RefId));
    public Task<SmsResponse> PaymentSucessProductAloPeyk(string mobile, int TemplateId, string code, string UserName, string RefId) =>
        SendSafely(nameof(PaymentSucessProductAloPeyk), mobile, () => _inner.PaymentSucessProductAloPeyk(mobile, TemplateId, code, UserName, RefId));
    public Task<SmsResponse> ProductSend(string mobile, int TemplateId, string code) =>
        SendSafely(nameof(ProductSend), mobile, () => _inner.ProductSend(mobile, TemplateId, code));
}
