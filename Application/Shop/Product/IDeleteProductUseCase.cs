namespace Application.Shop;

public interface IDeleteProductUseCase
{
    Task<bool?> ExecuteAsync(int productId);
}
