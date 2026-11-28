using Domain.Shop;

namespace Application.Shop;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync();
    Task<IReadOnlyList<Product>> GetFilteredAsync(int? categoryId, string sort);
    Task<IReadOnlyList<Product>> GetByCategoryAsync(int categoryId);
    Task<Product?> GetByIdAsync(int id);
    Task<IReadOnlyList<ProductImage>> GetImagesAsync(int productId);
    Task<ProductImage?> GetImageByIdAsync(int imageId);
    Task<bool> DeleteImageAsync(int imageId);
    Task<Product> InsertAsync(Product product);
    Task<Product> UpdateAsync(Product product);
    Task<ProductImage> InsertImageAsync(ProductImage image);
    Task<ProductBatch?> GetBatchByIdAsync(int batchId);
    Task<ProductBatch?> GetActiveBatchAsync(int productId);
    Task<IReadOnlyList<ProductBatch>> GetBatchesAsync(int productId);
    Task<ProductBatch> InsertBatchAsync(ProductBatch batch);
    Task<ProductBatch?> UpdateBatchAsync(ProductBatch batch);
}
