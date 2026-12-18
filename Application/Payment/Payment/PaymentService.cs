using Application.MainPage;
using Application.Legacy.Enums;
using Domain.Payment;
using System;
using System.Collections.Generic;
using System.Linq;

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

    public IReadOnlyList<PaymentGatewayOption> GetSupportedGateways() =>
        _gateways.Select(gateway => new PaymentGatewayOption(gateway.Name, gateway.DisplayName)).ToArray();

    public async Task<IReadOnlyList<PaymentGatewayOption>> GetEnabledGatewaysAsync()
    {
        var setting = await _settings.GetAsync();
        var enabledNames = GetEnabledNames(setting.EnabledPaymentGateways, setting.ActivePaymentGateway);
        return GetSupportedGateways()
            .Where(gateway => enabledNames.Contains(gateway.Name, StringComparer.OrdinalIgnoreCase))
            .ToArray();
    }

    public Task<PaymentFirstResponse> FirstRequestPayment(int orderId, int amount, string callbackUrl,
        string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer) =>
        FirstRequestPayment(orderId, amount, callbackUrl, description, email, mobile, type, IsSanbox, referrer, null);

    public async Task<PaymentFirstResponse> FirstRequestPayment(int orderId, int amount, string callbackUrl,
        string description, string email, string mobile, StoreType type, bool IsSanbox, string referrer, string? gateway)
    {
        if (!Uri.TryCreate(referrer, UriKind.Absolute, out var referrerUri) ||
            referrerUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(referrerUri.Host, MainSiteHost, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("درخواست پرداخت باید از دامنه اصلی سایت آغاز شود.");

        var setting = await _settings.GetAsync();
        var enabledNames = GetEnabledNames(setting.EnabledPaymentGateways, setting.ActivePaymentGateway);
        var selectedName = string.IsNullOrWhiteSpace(gateway)
            ? enabledNames.Contains(setting.ActivePaymentGateway, StringComparer.OrdinalIgnoreCase)
                ? setting.ActivePaymentGateway
                : enabledNames.FirstOrDefault()
            : gateway;
        if (string.IsNullOrWhiteSpace(selectedName))
            return new PaymentFirstResponse
            {
                Error = new PaymentFirstResponse.Errors { code = -1, message = "در حال حاضر هیچ درگاه پرداختی فعال نیست." }
            };
        if (!enabledNames.Contains(selectedName, StringComparer.OrdinalIgnoreCase))
            return new PaymentFirstResponse
            {
                Error = new PaymentFirstResponse.Errors { code = -1, message = "درگاه انتخاب‌شده در حال حاضر فعال نیست." }
            };

        var selectedGateway = FindGateway(selectedName);
        var result = await selectedGateway.StartAsync(new PaymentGatewayRequest(
            orderId, amount, callbackUrl, description, email, mobile,
            IsSanbox, referrerUri.GetLeftPart(UriPartial.Authority) + "/"));
        result.gateway = selectedGateway.Name;
        return result;
    }

    public Task<PaymentFinalResponse> VerifyGatewayPayment(string authority, int amount, string gateway,
        string? gatewayReference, bool isSandbox = false) =>
        FindGateway(gateway).VerifyAsync(authority, amount, gatewayReference, isSandbox);

    private static HashSet<string> GetEnabledNames(string? configuredNames, string? legacyActiveName)
    {
        var names = (configuredNames ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (names.Count == 0 && !string.IsNullOrWhiteSpace(legacyActiveName)) names.Add(legacyActiveName);
        return names;
    }

    private IPaymentGateway FindGateway(string? name) =>
        _gateways.FirstOrDefault(gateway => string.Equals(gateway.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"درگاه پرداخت «{name}» پیکربندی نشده است.");
}
