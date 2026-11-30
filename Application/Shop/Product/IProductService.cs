
using Application.Legacy.Dto.Shop.Batch;
using Application.Legacy.Dto.Shop.ProductDto;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Domain.Shop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface IProductService
    {
    
   
        public Task<IEnumerable<Product>> GetAll();
        public Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId);
        public Task<Product?> GetProductById(int ProductId);
        public Task<Product> Insert(Product product);
        public Task<Product> Update(Product product);
        public Task<IEnumerable<ProductImage>> GetProductImagesAsync(int productId);
        public Task<ProductImage> InsertImage(ProductImage productImage);
        public Task<bool> DeleteImage(int productImageId);
        public Task<ProductImage?> GetProductImageById(int productImageId);
        public Task<int> GetStockAsync(int productId);
        public Task<IEnumerable<Product>> GetByFilterAsync(int? categoryId, string sort);
        public Task<ShowProductDetailVm> GetShowProductDetailVmByProductId(int ProductId);
        Task<ProductBatchUsageDto?> GetBatchUsageAsync(int productBatchId);
        Task<ProductBatch?> GetProductBatchById(int BatchId);
        Task<bool> UpdateBatchAsync(ProductBatch productBatch);
        Task<bool> InsertBatchAsync(ProductBatch productBatch);
        Task<ProductBatch?> GetActiveBatchForProduct(int productId);
        Task<IEnumerable<BtachDetailListVm>> GetBatchesForProductAsync(int productId);
        Task<bool> DeactivateBatchAsync(int batchId);
        Task<bool?> DeleteProductAsync(int productId);

    }
}
