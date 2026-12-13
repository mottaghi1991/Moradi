using Domain.Payment;

namespace Application.Payment;

public sealed class PaymentTransactionService : IPaymentTransactionService
{
    private readonly IPaymentTransactionRepository _repository;

    public PaymentTransactionService(IPaymentTransactionRepository repository) => _repository = repository;

    public Task<PaymentTransaction?> GetByOrderAndGatewayTokenAsync(PaymentOrderType orderType, int orderId, string gatewayToken) =>
        _repository.GetByOrderAndGatewayTokenAsync(orderType, orderId, gatewayToken);

    public Task AddAsync(PaymentTransaction transaction) => _repository.AddAsync(transaction);

    public Task<bool> MarkVerifiedAsync(Guid id, string referenceId, DateTime verifiedAtUtc) =>
        _repository.MarkVerifiedAsync(id, referenceId, verifiedAtUtc);
}
