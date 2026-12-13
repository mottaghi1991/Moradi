using Application.MainPage;
using Application.Legacy.Enums;
using Domain.Payment;

namespace Application.Payment;

public sealed class PaymentService : IPayment
{
    private const string MainSiteHost = "drmoradi-diet.com";
    private readonly ISiteSettingsService _settings;
    private readonly IReadOnlyCollection<IPaymentGateway> _gateways;

    public PaymentService(ISiteSettingsService settings, IEnumerable<IPaymentGateway> gateways)
    {
        _settings = settings;
        _gateways = gateways.ToArray();
    }

    public async Task<PaymentFirstResponse> FirstRequestPayment(int orderId, int amount, string callbackUrl,
        string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer)
    {
        if (!Uri.TryCreate(referrer, UriKind.Absolute, out var referrerUri) ||
            referrerUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(referrerUri.Host, MainSiteHost, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("درخواست پرداخت باید از دامنه اصلی سایت آغاز شود.");

        var setting = await _settings.GetAsync();
        var gateway = FindGateway(setting.ActivePaymentGateway);
        var result = await gateway.StartAsync(new PaymentGatewayRequest(
            orderId, amount, callbackUrl, description, email, mobile,
            IsSanbox, referrerUri.GetLeftPart(UriPartial.Authority) + "/"));
        result.gateway = gateway.Name;
        return result;
    }

    public Task<PaymentFinalResponse> VerifyPayment(string authority, int amount, StoreType type, bool IsSanbox,
        Func<Task>? applyDatabaseEffects = null) => VerifyGatewayPayment(authority, amount, "Zarinpal", null, IsSanbox);

    public Task<PaymentFinalResponse> VerifyPayment(string authority, int amount, StoreType type, bool IsSanbox,
        Func<Task>? applyDatabaseEffects, string? gatewayReference) =>
        VerifyGatewayPayment(authority, amount, "Zarinpal", gatewayReference, IsSanbox);

    public Task<PaymentFinalResponse> VerifyGatewayPayment(string authority, int amount, string gateway,
        string? gatewayReference, bool isSandbox = false) =>
        FindGateway(gateway).VerifyAsync(authority, amount, gatewayReference, isSandbox);

    private IPaymentGateway FindGateway(string? name) =>
        _gateways.FirstOrDefault(gateway => string.Equals(gateway.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"درگاه پرداخت «{name}» پیکربندی نشده است.");
}
