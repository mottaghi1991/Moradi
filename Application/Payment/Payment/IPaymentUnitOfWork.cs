namespace Application.Payment;

public interface IPaymentUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation);
}
