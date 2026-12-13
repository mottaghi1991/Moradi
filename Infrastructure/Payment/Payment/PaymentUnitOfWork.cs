using Application.Payment;
using Infrastructure.Persistence;

namespace Infrastructure.Payment;

public sealed class PaymentUnitOfWork : IPaymentUnitOfWork
{
    private readonly MyContext _context;

    public PaymentUnitOfWork(MyContext context) => _context = context;

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }
}
