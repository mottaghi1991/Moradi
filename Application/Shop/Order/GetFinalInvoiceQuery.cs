using Application.Legacy.Dto.Shop.Address;

namespace Application.Shop;

public sealed class GetFinalInvoiceQuery : IGetFinalInvoiceQuery
{
    private readonly IAddress _addresses;
    private readonly ICart _cart;

    public GetFinalInvoiceQuery(IAddress addresses, ICart cart)
    {
        _addresses = addresses;
        _cart = cart;
    }

    public async Task<FinalInvoiceVM?> Execute(int userId, int addressId, int? deliveryPrice = null)
    {
        var address = await _addresses.GetAddresById(addressId);
        if (address == null)
            return null;

        var cart = await _cart.GetCartByUserId(userId);
        if (cart == null)
            return null;

        var price = deliveryPrice ?? await _cart.CalculatePrice(userId, address.provinceId);
        if (price == 0)
            return null;

        return new FinalInvoiceVM
        {
            Address = address,
            Items = cart.Items,
            SendPrice = price
        };
    }
}
