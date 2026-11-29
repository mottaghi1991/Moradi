using Domain.Shop;
using Domain;

namespace Application.Shop;

public sealed class CreateShopOrderUseCase : ICreateShopOrderUseCase
{
    private readonly ICart _cart;
    private readonly IOrder _order;
    private readonly IAddress _address;
    private readonly IDiscount _discount;

    public CreateShopOrderUseCase(ICart cart, IOrder order, IAddress address, IDiscount discount)
    {
        _cart = cart;
        _order = order;
        _address = address;
        _discount = discount;
    }

    public async Task<ShopOrderCreationResult> Execute(int userId, int addressId, int sendPrice, string? discountCode)
    {
        var address = await _address.GetAddresById(addressId);
        if (address == null)
            return new(null, true);

        var cart = await _cart.GetCartByUserId(userId);
        if (cart == null)
            return new(null, false);

        var deliveryMethod = sendPrice == 0 ? DeliveryMethod.Post : DeliveryMethod.AloPeyk;
        var price = sendPrice == 0
            ? await _cart.CalculatePrice(userId, address.provinceId)
            : sendPrice * 10;

        if (price == 0)
            return new(null, true);

        var order = await _order.FillOrder(cart, userId, addressId, price, deliveryMethod);
        if (order == null)
            return new(null, false);

        var discount = string.IsNullOrWhiteSpace(discountCode)
            ? null
            : await _discount.GetDiscountByCode(discountCode);
        if (discount != null)
        {
            discount.OrderId = order.Id;
            await _discount.update(discount);
            order.TotalAmount -= order.TotalAmount * discount.Percent / 100;
            await _order.Update(order);
        }

        return new(order, false);
    }
}
