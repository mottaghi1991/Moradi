using Application.Payment;
using Domain.Payment;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Payment;

public sealed class PaymentTransactionRepository : IPaymentTransactionRepository
{
    private readonly MyContext _context;

    public PaymentTransactionRepository(MyContext context) => _context = context;

    public Task<PaymentTransaction?> GetByOrderAndGatewayTokenAsync(PaymentOrderType orderType, int orderId, string gatewayToken) =>
        _context.PaymentTransactions.SingleOrDefaultAsync(transaction =>
            transaction.OrderType == orderType && transaction.OrderId == orderId && transaction.GatewayToken == gatewayToken);

    public async Task AddAsync(PaymentTransaction transaction)
    {
        await _context.PaymentTransactions.AddAsync(transaction);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> MarkVerifiedAsync(Guid id, string referenceId, DateTime verifiedAtUtc)
    {
        var transaction = await _context.PaymentTransactions.FindAsync(id);
        if (transaction is null) return false;
        transaction.Status = PaymentTransactionStatus.Verified;
        transaction.ReferenceId = referenceId;
        transaction.VerifiedAtUtc = verifiedAtUtc;
        return await _context.SaveChangesAsync() > 0;
    }
}
