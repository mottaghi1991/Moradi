using Domain.Payment;

namespace Application.Payment;

public interface IPaymentTransactionService
{
    Task<PaymentTransaction?> GetByOrderAndGatewayTokenAsync(PaymentOrderType orderType, int orderId, string gatewayToken);
    Task AddAsync(PaymentTransaction transaction);
    Task<bool> MarkVerifiedAsync(Guid id, string referenceId, DateTime verifiedAtUtc);
}
