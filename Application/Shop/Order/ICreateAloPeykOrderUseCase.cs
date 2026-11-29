namespace Application.Shop;

public interface ICreateAloPeykOrderUseCase
{
    Task<bool?> Execute(int orderId);
}
