namespace Application.Shop;

public sealed class DeleteProductUseCase : IDeleteProductUseCase
{
    private readonly IProduct _products;

    public DeleteProductUseCase(IProduct products) => _products = products;

    public async Task<bool?> ExecuteAsync(int productId)
    {
        var product = await _products.GetProductById(productId);
        if (product == null)
            return null;

        product.IsDeleted = true;
        product.DeleteTime = DateTime.Now;
        return await _products.Update(product) != null;
    }
}
