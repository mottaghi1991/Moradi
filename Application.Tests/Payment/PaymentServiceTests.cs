using Application.MainPage;
using Application.Payment;
using Application.Legacy.Enums;
using Domain.Main;
using Domain.Payment;
using Moq;
using Xunit;

namespace Application.Tests.Payment;

public sealed class PaymentServiceTests
{
    [Fact]
    public async Task GetEnabledGateways_ReturnsOnlyEnabledRegisteredProviders()
    {
        var service = CreateService("Behpardakht", "Zarinpal", new TestGateway("Zarinpal"), new TestGateway("Behpardakht"));

        var gateways = await service.GetEnabledGatewaysAsync();

        Assert.Single(gateways);
        Assert.Equal("Behpardakht", gateways[0].Name);
    }

    [Fact]
    public async Task FirstRequestPayment_UsesGatewaySelectedByCustomer()
    {
        var zarinpal = new TestGateway("Zarinpal");
        var behpardakht = new TestGateway("Behpardakht");
        var service = CreateService("Zarinpal,Behpardakht", "Zarinpal", zarinpal, behpardakht);

        var result = await service.FirstRequestPayment(42, 1200, "https://example.test/callback", "order",
            string.Empty, string.Empty, StoreType.Diet, false, "https://drmoradi-diet.com/", "Behpardakht");

        Assert.Equal("Behpardakht", result.gateway);
        Assert.Equal(1, behpardakht.StartCount);
        Assert.Equal(0, zarinpal.StartCount);
    }

    [Fact]
    public async Task FirstRequestPayment_RejectsDisabledGateway()
    {
        var zarinpal = new TestGateway("Zarinpal");
        var behpardakht = new TestGateway("Behpardakht");
        var service = CreateService("Zarinpal", "Zarinpal", zarinpal, behpardakht);

        var result = await service.FirstRequestPayment(42, 1200, "https://example.test/callback", "order",
            string.Empty, string.Empty, StoreType.Diet, false, "https://drmoradi-diet.com/", "Behpardakht");

        Assert.NotNull(result.Error);
        Assert.Equal(0, behpardakht.StartCount);
    }

    private static PaymentService CreateService(string enabled, string active, params IPaymentGateway[] gateways)
    {
        var settings = new Mock<ISiteSettingsService>();
        settings.Setup(x => x.GetAsync()).ReturnsAsync(new Setting
        {
            EnabledPaymentGateways = enabled,
            ActivePaymentGateway = active
        });
        return new PaymentService(settings.Object, gateways);
    }

    private sealed class TestGateway(string name) : IPaymentGateway
    {
        public string Name => name;
        public string DisplayName => name;
        public int StartCount { get; private set; }

        public Task<PaymentFirstResponse> StartAsync(PaymentGatewayRequest request)
        {
            StartCount++;
            return Task.FromResult(new PaymentFirstResponse { data = new PaymentFirstResponse.Data { authority = "token" } });
        }

        public Task<PaymentFinalResponse> VerifyAsync(string authority, int amount, string? gatewayReference, bool isSandbox) =>
            Task.FromResult(new PaymentFinalResponse());
    }
}
