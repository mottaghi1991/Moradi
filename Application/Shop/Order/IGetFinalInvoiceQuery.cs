using Application.Legacy.Dto.Shop.Address;

namespace Application.Shop;

public interface IGetFinalInvoiceQuery
{
    Task<FinalInvoiceVM?> Execute(int userId, int addressId, int? deliveryPrice = null);
}
