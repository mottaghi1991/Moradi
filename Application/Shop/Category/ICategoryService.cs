

using Domain.Shop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface ICategoryService
    {
        Task<IEnumerable<Category>> GetAllByActive(bool active);
        public Task<IEnumerable<Category>> GetAllCategory();
     
        public Task<Category> Insert(Category Category);
        public Task<Category> Update(Category Category);
        public Task<bool> Delete(int CategoryId);
        public Task<Category?> GetCategoryById(int CategoryId);
        public Task<IEnumerable<ProductCategory>> GetCateoryOfProduct(int ProductId);
        Task<bool> BulkDeletePC(List<ProductCategory> productCategories);
        Task<bool> BulkInsertPC(List<ProductCategory> productCategories);
        Task<bool> ReplaceProductCategoriesAsync(int productId, IReadOnlyCollection<ProductCategory> replacement);
    }
}
