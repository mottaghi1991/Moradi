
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
    public interface IProduct
    {
    
   
        public Task<IEnumerable<Product>> GetAll();
        public Task<IEnumerable<Product>> GetProductBybcategory(int CategoryId);
        public Task<Product?> GetProductById(int ProductId);
        public Task<Product> Insert(Product product);
        public Task<Product> Update(Product product);
        public Task<IEnumerable<ProductImage>> GetAllImageOfProductById(int ProductId);
        public Task<ProductImage> InsertImage(ProductImage productImage);
        public Task<bool> DeleteImage(int productImageId);
        public Task<ProductImage?> GetProductImageById(int productImageId);
        public Task<int> GetStockAsync(int productId);
        public Task<IEnumerable<Product>> getByFilter(int? categoryId, string sort);
        public Task<ShowProductDetailVm> GetShowProductDetailVmByProductId(int ProductId);
        Task<ProductBatchUsageDto> GetBatchUsageAsync(int productBatchId);
        Task<ProductBatch?> GetProductBatchById(int BatchId);
        Task<bool> UpdateBatchId(ProductBatch productBatch);
        Task<bool> InsertBatchId(ProductBatch productBatch);
        Task<ProductBatch?> GetActiveBatchForProduct(int productId);
        Task<IEnumerable<BtachDetailListVm>> GetAllBatchForProduct(int productId);
        Task<bool> deActiveBatch(int BatchId);

    }
}
