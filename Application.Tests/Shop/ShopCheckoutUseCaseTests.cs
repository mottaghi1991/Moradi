using Application.Legacy.Dto.Shop.ProductDto;
using Application.Shop;
using Domain;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ShopCheckoutUseCaseTests
{
    [Fact]
    public async Task GetFinalInvoiceAsync_WhenAddressIsMissing_ReturnsNull()
    {
        var (useCase, _, _, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync((ShippingAddres?)null);

        var result = await useCase.GetFinalInvoiceAsync(1, 8);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetFinalInvoiceAsync_WhenCartIsMissing_ReturnsNull()
    {
        var (useCase, carts, _, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(new ShippingAddres { Id = 8, provinceId = 4 });
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync((Cart?)null);

        var result = await useCase.GetFinalInvoiceAsync(1, 8, 100);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetFinalInvoiceAsync_WithProvidedDeliveryPrice_ReturnsInvoiceWithoutRecalculatingPrice()
    {
        var address = new ShippingAddres { Id = 8, provinceId = 4 };
        var cart = new Cart { Items = new List<CartItem> { new() { ProductId = 7, Quantity = 2 } } };
        var (useCase, carts, _, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(address);
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync(cart);

        var result = await useCase.GetFinalInvoiceAsync(1, 8, 125);

        Assert.NotNull(result);
        Assert.Same(address, result.Address);
        Assert.Same(cart.Items, result.Items);
        Assert.Equal(125, result.SendPrice);
        carts.Verify(x => x.CalculateDeliveryPriceAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_ForPostShipping_CalculatesAmountsAndCreatesPendingOrder()
    {
        var cart = CreateCart();
        var (useCase, carts, orders, addresses, products) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(new ShippingAddres { Id = 8, provinceId = 4 });
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync(cart);
        carts.Setup(x => x.CalculateDeliveryPriceAsync(1, 4)).ReturnsAsync(70);
        products.Setup(x => x.GetBatchUsageAsync(11)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 3 });
        orders.Setup(x => x.CompleteCheckout(It.IsAny<Order>(), 1, It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(true);

        var result = await useCase.CreateOrderAsync(1, 8, 0, null);

        Assert.False(result.InvalidAddressOrPrice);
        Assert.NotNull(result.Order);
        Assert.Equal(200, result.Order.Amount);
        Assert.Equal(70, result.Order.SendPrice);
        Assert.Equal(270, result.Order.TotalAmount);
        Assert.Equal(DeliveryMethod.Post, result.Order.DeliveryMethod);
        Assert.Equal(OrderStatus.Pending, result.Order.Status);
        Assert.Single(result.Order.OrderItems);
        carts.Verify(x => x.CalculateDeliveryPriceAsync(1, 4), Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_ForAloPeyk_ConvertsShippingPriceAndAppliesDiscount()
    {
        var cart = CreateCart();
        var discount = new Discount { Percent = 10 };
        var (useCase, carts, orders, addresses, products, discounts) = CreateUseCaseWithDiscounts();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(new ShippingAddres { Id = 8, provinceId = 4 });
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync(cart);
        products.Setup(x => x.GetBatchUsageAsync(11)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 3 });
        orders.Setup(x => x.CompleteCheckout(It.IsAny<Order>(), 1, It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(true);
        discounts.Setup(x => x.GetDiscountByCode("SAVE10")).ReturnsAsync(discount);

        var result = await useCase.CreateOrderAsync(1, 8, 5, "SAVE10");

        Assert.NotNull(result.Order);
        Assert.Equal(DeliveryMethod.AloPeyk, result.Order.DeliveryMethod);
        Assert.Equal(50, result.Order.SendPrice);
        Assert.Equal(225, result.Order.TotalAmount);
        Assert.Equal(result.Order.Id, discount.OrderId);
        discounts.Verify(x => x.update(discount), Times.Once);
        orders.Verify(x => x.Update(result.Order), Times.Once);
        carts.Verify(x => x.CalculateDeliveryPriceAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_WhenAnyCartProductHasNoActiveBatch_DoesNotCreateOrder()
    {
        var cart = CreateCart();
        cart.Items.First().Product.ProductBatches = new List<ProductBatch>();
        var (useCase, carts, orders, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(new ShippingAddres { Id = 8, provinceId = 4 });
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync(cart);

        var result = await useCase.CreateOrderAsync(1, 8, 5, null);

        Assert.Null(result.Order);
        Assert.False(result.InvalidAddressOrPrice);
        orders.Verify(x => x.CompleteCheckout(It.IsAny<Order>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_WhenAddressIsMissing_ReturnsInvalidAddressOrPrice()
    {
        var (useCase, _, orders, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync((ShippingAddres?)null);

        var result = await useCase.CreateOrderAsync(1, 8, 0, null);

        Assert.True(result.InvalidAddressOrPrice);
        Assert.Null(result.Order);
        orders.Verify(x => x.CompleteCheckout(It.IsAny<Order>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_WhenPostagePriceIsZero_ReturnsInvalidAddressOrPrice()
    {
        var (useCase, carts, orders, addresses, _) = CreateUseCase();
        addresses.Setup(x => x.GetAddresById(8)).ReturnsAsync(new ShippingAddres { Id = 8, provinceId = 4 });
        carts.Setup(x => x.GetCartByUserId(1)).ReturnsAsync(CreateCart());
        carts.Setup(x => x.CalculateDeliveryPriceAsync(1, 4)).ReturnsAsync(0);

        var result = await useCase.CreateOrderAsync(1, 8, 0, null);

        Assert.True(result.InvalidAddressOrPrice);
        Assert.Null(result.Order);
        orders.Verify(x => x.CompleteCheckout(It.IsAny<Order>(), It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
    }

    private static Cart CreateCart() => new()
    {
        Items = new List<CartItem>
        {
            new()
            {
                ProductId = 7,
                ProductBatchId = 11,
                Quantity = 2,
                UnitPrice = 90,
                Product = new Product
                {
                    ProductBatches = new List<ProductBatch> { new() { Id = 11, IsActive = true, Price = 100 } }
                }
            }
        }
    };

    private static (ShopCheckoutUseCase UseCase, Mock<ICartService> Carts, Mock<IOrderService> Orders,
        Mock<IAddressService> Addresses, Mock<IProductService> Products) CreateUseCase()
    {
        var carts = new Mock<ICartService>();
        var orders = new Mock<IOrderService>();
        var addresses = new Mock<IAddressService>();
        var products = new Mock<IProductService>();
        var discounts = new Mock<IDiscountService>();
        return (new ShopCheckoutUseCase(carts.Object, orders.Object, products.Object, addresses.Object, discounts.Object),
            carts, orders, addresses, products);
    }

    private static (ShopCheckoutUseCase UseCase, Mock<ICartService> Carts, Mock<IOrderService> Orders,
        Mock<IAddressService> Addresses, Mock<IProductService> Products, Mock<IDiscountService> Discounts)
        CreateUseCaseWithDiscounts()
    {
        var carts = new Mock<ICartService>();
        var orders = new Mock<IOrderService>();
        var addresses = new Mock<IAddressService>();
        var products = new Mock<IProductService>();
        var discounts = new Mock<IDiscountService>();
        return (new ShopCheckoutUseCase(carts.Object, orders.Object, products.Object, addresses.Object, discounts.Object),
            carts, orders, addresses, products, discounts);
    }
}
