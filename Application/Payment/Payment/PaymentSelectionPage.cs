using Domain.Payment;

namespace Application.Payment;

public sealed record PaymentSelectionPage(int OrderId, IReadOnlyList<PaymentGatewayOption> Gateways);
