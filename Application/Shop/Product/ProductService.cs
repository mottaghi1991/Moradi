using Application.Legacy.Dto.Shop.Batch;
using Application.Legacy.Dto.Shop.ProductDto;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Domain.Shop;
using System.Linq;

namespace Application.Shop;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _repository;
    private readonly IOrderItemService _orderItems;
    public ProductService(IProductRepository repository, IOrderItemService orderItems)
    { _repository = repository; _orderItems = orderItems; }
    public Task<IEnumerable<Product>> GetAll() => AsEnumerable(_repository.GetAllAsync());
    public Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId) => AsEnumerable(_repository.GetByCategoryAsync(categoryId));
    public Task<Product?> GetProductById(int ProductId) => _repository.GetByIdAsync(ProductId);
    public Task<Product> Insert(Product product) => _repository.InsertAsync(product);
    public Task<Product> Update(Product product) => _repository.UpdateAsync(product);
    public Task<IEnumerable<ProductImage>> GetProductImagesAsync(int productId) => AsEnumerable(_repository.GetImagesAsync(productId));
    public Task<ProductImage> InsertImage(ProductImage productImage) => _repository.InsertImageAsync(productImage);
    public Task<bool> DeleteImage(int productImageId) => _repository.DeleteImageAsync(productImageId);
    public Task<ProductImage?> GetProductImageById(int productImageId) => _repository.GetImageByIdAsync(productImageId);
    public Task<IEnumerable<Product>> GetByFilterAsync(int? categoryId, string sort) => AsEnumerable(_repository.GetFilteredAsync(categoryId, sort));
    public async Task<ShowProductDetailVm> GetShowProductDetailVmByProductId(int ProductId)
    {
        var product = await _repository.GetByIdAsync(ProductId);
        var batch = product?.ProductBatches?.Where(item => item.IsActive)
            .OrderBy(item => item.CreateDate).ThenBy(item => item.Id).FirstOrDefault();
        var images = await _repository.GetImagesAsync(ProductId);
        if (batch is null)
            return new ShowProductDetailVm { Id = ProductId, ProductName = product?.ProductName ?? string.Empty, Attrib = product?.Attrib, Price = 0, Stock = 0, ImageUrl = product?.ImageUrl, productImages = images };

        var sold = await _orderItems.GetSumOrderItembyBatchId(batch.Id);
        return new ShowProductDetailVm
        {
            Id = ProductId,
            ProductName = product?.ProductName ?? string.Empty,
            Attrib = product?.Attrib,
            Price = batch.Price,
            Stock = Math.Max(batch.Stock - sold, 0),
            ImageUrl = product?.ImageUrl,
            productImages = images,
            Video = product?.Video
        };
    }
    public async Task<ProductBatchUsageDto?> GetBatchUsageAsync(int productBatchId)
    {
        var batch = await _repository.GetBatchByIdAsync(productBatchId);
        if (batch is null)
            return null;

        var sold = await _orderItems.GetSumOrderItembyBatchId(productBatchId);
        return new ProductBatchUsageDto
        {
            ProductBatchId = batch.Id,
            InitialStock = batch.Stock,
            SoldCount = sold,
            RemainingCount = Math.Max(batch.Stock - sold, 0)
        };
    }
    public Task<ProductBatch?> GetProductBatchById(int BatchId) => _repository.GetBatchByIdAsync(BatchId);
    public async Task<bool> UpdateBatchAsync(ProductBatch productBatch) => await _repository.UpdateBatchAsync(productBatch) is not null;
    public async Task<bool> InsertBatchAsync(ProductBatch productBatch) => await _repository.InsertBatchAsync(productBatch) is not null;
    public Task<ProductBatch?> GetActiveBatchForProduct(int productId) => _repository.GetActiveBatchAsync(productId);
    public async Task<IEnumerable<BtachDetailListVm>> GetBatchesForProductAsync(int productId)
    {
        var result = new List<BtachDetailListVm>();
        foreach (var batch in await _repository.GetBatchesAsync(productId))
        {
            var usage = await GetBatchUsageAsync(batch.Id);
            result.Add(new BtachDetailListVm
            {
                ProductID = batch.ProductID,
                CreateDate = batch.CreateDate,
                IsActive = batch.IsActive,
                OffPricePercent = batch.OffPricePercent,
                Price = batch.Price,
                Stock = batch.Stock,
                Product = batch.Product,
                Sold = usage?.SoldCount ?? 0,
                Remain = usage?.RemainingCount ?? batch.Stock,
                Id = batch.Id
            });
        }
        return result;
    }
    public async Task<int> GetStockAsync(int productId)
    {
        var batch = await _repository.GetActiveBatchAsync(productId);
        return batch is null ? 0 : Math.Max(batch.Stock - await _orderItems.GetSumOrderItembyBatchId(batch.Id), 0);
    }

    public async Task<bool> DeactivateBatchAsync(int batchId)
    {
        var usage = await GetBatchUsageAsync(batchId);
        if (usage?.RemainingCount != 0)
            return false;

        var batch = await _repository.GetBatchByIdAsync(batchId);
        if (batch is null)
            return false;

        batch.IsActive = false;
        return await _repository.UpdateBatchAsync(batch) is not null;
    }
    public async Task<bool?> DeleteProductAsync(int productId)
    {
        var product = await GetProductById(productId);
        if (product is null) return null;
        product.IsDeleted = true;
        product.DeleteTime = DateTime.Now;
        return await Update(product) is not null;
    }
    private static async Task<IEnumerable<T>> AsEnumerable<T>(Task<IReadOnlyList<T>> task) => await task;
}
