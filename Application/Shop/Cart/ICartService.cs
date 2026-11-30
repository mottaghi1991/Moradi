using Application.Legacy.Dto.Shop.CartDto;
using Domain.Shop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface ICartService
    {


      
        public Task<bool> AddToDbCart(int userId, int productId, int quantity, int batchId, decimal unitPrice);
 
        public Task<IEnumerable<CartItemDto>> UpdateCart(int UserId);

        public Task<Cart?> GetCartByUserId(int UserId);
        public Task<bool> Insert(Cart cart);
        public Task<bool> Update(Cart cart);
       public Task<CartItem?> GetCartItemAsync(int UserId, int productId);
        public Task UpdateCartItemAsync(int userId, int productId, int quantity);
        Task<bool> RemoveUserCart(int UserId);
        Task<CartAddResult> AddCartItemAsync(int userId, int productId, int quantity);
        Task MergeGuestCartAsync(int userId, IEnumerable<CartItemDto> guestCart);
        Task<CartQuantityOutcome> UpdateQuantityAsync(int userId, int productId, int quantity);
        Task<IReadOnlyList<CartDisplayItem>> GetDisplayItemsAsync(int userId, bool useActiveBatchPrice);
        Task<int> CalculateDeliveryPriceAsync(int userId, int provinceId);


    }
}
