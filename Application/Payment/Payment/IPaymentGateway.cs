using Domain.Payment;

namespace Application.Payment;

public interface IPaymentGateway
{
    string Name { get; }
    string DisplayName { get; }
    Task<PaymentFirstResponse> StartAsync(PaymentGatewayRequest request);
    Task<PaymentFinalResponse> VerifyAsync(string authority, int amount, string? gatewayReference, bool isSandbox);
}

public sealed record PaymentGatewayRequest(
    int OrderId,
    int Amount,
    string CallbackUrl,
    string Description,
    string Email,
    string Mobile,
    bool IsSandbox,
    string Referrer);
