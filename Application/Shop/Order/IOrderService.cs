using Application.Legacy.Dto.ViewModel.main;
using Domain;
using Domain.Shop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Shop
{
    public interface IOrderService
    {
        Task<bool> CompleteCheckout(Order order, int userId, IReadOnlyCollection<int> batchIdsToDeactivate);
        Task<bool> Insert(Order order);
        Task<bool> Update(Order order);
        Task<Order?> GetOrderByUserId(int userId);
        Task<IEnumerable<Order>> GetAllOrderByUserId(int userId);
        Task<bool> UpdateToFirstPay(int orderId, string Aauthority);
        Task<bool> TrySetPendingPaymentAuthority(int orderId, int userId, string? previousAuthority, string authority);
        Task<Order?> GetOrderById(int orderId);
        Task<Order?> GetOrderByAutority(string Autority);
        Task<bool> UpdateToFinaltPay(Order order);
        Task<bool> TryMarkPaid(string authority, int amount, string referenceId, DateTime paidAt);
        Task<IEnumerable<Order>> GetAllOrder();
        Task<Paging<Order>> GetPagedOrdersAsync(int? userId, string paymentStatus, string fullName, string mobile, int pageNumber, int pageSize);


    }
}
