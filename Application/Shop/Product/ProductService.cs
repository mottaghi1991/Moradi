using Application.Legacy.Dto.Shop.Batch;
using Application.Legacy.Dto.Shop.ProductDto;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Domain.Shop;

namespace Application.Shop;

public sealed class ProductService : IProduct
{
    private readonly IProductRepository _repository;
    private readonly IOrderItem _orderItems;
    public ProductService(IProductRepository repository, IOrderItem orderItems) { _repository = repository; _orderItems = orderItems; }
    public Task<IEnumerable<Product>> GetAll() => AsEnumerable(_repository.GetAllAsync());
    public Task<IEnumerable<Product>> GetProductBybcategory(int CategoryId) => AsEnumerable(_repository.GetByCategoryAsync(CategoryId));
    public Task<Product?> GetProductById(int ProductId) => _repository.GetByIdAsync(ProductId);
    public Task<Product> Insert(Product product) => _repository.InsertAsync(product);
    public Task<Product> Update(Product product) => _repository.UpdateAsync(product);
    public Task<IEnumerable<ProductImage>> GetAllImageOfProductById(int ProductId) => AsEnumerable(_repository.GetImagesAsync(ProductId));
    public Task<ProductImage> InsertImage(ProductImage productImage) => _repository.InsertImageAsync(productImage);
    public Task<bool> DeleteImage(int productImageId) => _repository.DeleteImageAsync(productImageId);
    public Task<ProductImage?> GetProductImageById(int productImageId) => _repository.GetImageByIdAsync(productImageId);
    public async Task<IEnumerable<Product>> getByFilter(int? categoryId, string sort) => await _repository.GetFilteredAsync(categoryId, sort);
    public async Task<ShowProductDetailVm> GetShowProductDetailVmByProductId(int ProductId)
    {
        var product = await _repository.GetByIdAsync(ProductId);
        var batch = product?.ProductBatches?.Where(x => x.IsActive).OrderBy(x => x.CreateDate).ThenBy(x => x.Id).FirstOrDefault();
        var images = await _repository.GetImagesAsync(ProductId);
        if (batch is null) return new ShowProductDetailVm { Id = ProductId, ProductName = product?.ProductName ?? "", Attrib = product?.Attrib, Price = 0, Stock = 0, ImageUrl = product?.ImageUrl, productImages = images };
        var sold = await _orderItems.GetSumOrderItembyBatchId(batch.Id);
        return new ShowProductDetailVm { Id = ProductId, ProductName = product?.ProductName ?? "", Attrib = product?.Attrib, Price = batch.Price, Stock = Math.Max(batch.Stock - sold, 0), ImageUrl = product?.ImageUrl, productImages = images, Video = product?.Video };
    }
    public async Task<ProductBatchUsageDto?> GetBatchUsageAsync(int productBatchId)
    {
        var batch = await _repository.GetBatchByIdAsync(productBatchId);
        if (batch is null) return null;
        var sold = await _orderItems.GetSumOrderItembyBatchId(productBatchId);
        return new ProductBatchUsageDto { ProductBatchId = batch.Id, InitialStock = batch.Stock, SoldCount = sold, RemainingCount = Math.Max(batch.Stock - sold, 0) };
    }
    public Task<ProductBatch?> GetProductBatchById(int BatchId) => _repository.GetBatchByIdAsync(BatchId);
    public async Task<bool> UpdateBatchId(ProductBatch productBatch) => await _repository.UpdateBatchAsync(productBatch) is not null;
    public async Task<bool> InsertBatchId(ProductBatch productBatch) => await _repository.InsertBatchAsync(productBatch) is not null;
    public Task<ProductBatch?> GetActiveBatchForProduct(int productId) => _repository.GetActiveBatchAsync(productId);
    public async Task<IEnumerable<BtachDetailListVm>> GetAllBatchForProduct(int productId)
    {
        var result = new List<BtachDetailListVm>();
        foreach (var batch in await _repository.GetBatchesAsync(productId))
        {
            var usage = await GetBatchUsageAsync(batch.Id);
            result.Add(new BtachDetailListVm { ProductID = batch.ProductID, CreateDate = batch.CreateDate, IsActive = batch.IsActive, OffPricePercent = batch.OffPricePercent, Price = batch.Price, Stock = batch.Stock, Product = batch.Product, Sold = usage?.SoldCount ?? 0, Remain = usage?.RemainingCount ?? batch.Stock, Id = batch.Id });
        }
        return result;
    }
    public async Task<int> GetStockAsync(int productId)
    {
        var batch = await _repository.GetActiveBatchAsync(productId);
        return batch is null ? 0 : Math.Max(batch.Stock - await _orderItems.GetSumOrderItembyBatchId(batch.Id), 0);
    }
    public async Task<bool> deActiveBatch(int BatchId)
    {
        var usage = await GetBatchUsageAsync(BatchId);
        if (usage?.RemainingCount != 0) return false;
        var batch = await _repository.GetBatchByIdAsync(BatchId);
        if (batch is null) return false;
        batch.IsActive = false;
        return await _repository.UpdateBatchAsync(batch) is not null;
    }
    private static async Task<IEnumerable<T>> AsEnumerable<T>(Task<IReadOnlyList<T>> task) => await task;
}
