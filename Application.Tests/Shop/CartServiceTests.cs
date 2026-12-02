using Application.Legacy.Dto.Shop.CartDto;
using Application.Legacy.Dto.Shop.ProductDto;
using Application.Legacy.Dto.ViewModel.Store.ProductDto;
using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class CartServiceTests
{
    [Fact]
    public async Task AddCartItemAsync_WhenProductDoesNotExist_ReturnsInvalidProduct()
    {
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync((ShowProductDetailVm)null!);

        var result = await service.AddCartItemAsync(1, 7, 1);

        Assert.Equal(CartAddOutcome.InvalidProduct, result.Outcome);
        repository.Verify(x => x.AddProductAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task AddCartItemAsync_WhenStockIsEmpty_ReturnsOutOfStock()
    {
        var (service, products, _, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync(new ShowProductDetailVm { Stock = 0 });

        var result = await service.AddCartItemAsync(1, 7, 1);

        Assert.Equal(CartAddOutcome.OutOfStock, result.Outcome);
    }

    [Fact]
    public async Task AddCartItemAsync_WhenQuantityExceedsStock_ReturnsQuantityExceedsStock()
    {
        var (service, products, _, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync(new ShowProductDetailVm { Stock = 2 });

        var result = await service.AddCartItemAsync(1, 7, 3);

        Assert.Equal(CartAddOutcome.QuantityExceedsStock, result.Outcome);
    }

    [Fact]
    public async Task AddCartItemAsync_WhenNoActiveBatch_ReturnsFailed()
    {
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync(new ShowProductDetailVm { Stock = 2 });
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync((ProductBatch?)null);

        var result = await service.AddCartItemAsync(1, 7, 1);

        Assert.Equal(CartAddOutcome.Failed, result.Outcome);
        repository.Verify(x => x.AddProductAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task AddCartItemAsync_WhenValid_AddsUsingActiveBatchPriceAndReturnsCart()
    {
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync(new ShowProductDetailVm { Stock = 4 });
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 11, Price = 2500 });
        repository.Setup(x => x.AddProductAsync(1, 7, 2, 11, 2500)).ReturnsAsync(true);
        repository.Setup(x => x.GetItemsAsync(1)).ReturnsAsync(new List<CartItemDto>());

        var result = await service.AddCartItemAsync(1, 7, 2);

        Assert.Equal(CartAddOutcome.Added, result.Outcome);
        Assert.Equal(4, result.Stock);
        repository.Verify(x => x.AddProductAsync(1, 7, 2, 11, 2500), Times.Once);
    }

    [Fact]
    public async Task AddCartItemAsync_WhenRepositoryRejectsAdd_ReturnsFailed()
    {
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetShowProductDetailVmByProductId(7)).ReturnsAsync(new ShowProductDetailVm { Stock = 3 });
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 11, Price = 2500 });
        repository.Setup(x => x.AddProductAsync(1, 7, 1, 11, 2500)).ReturnsAsync(false);

        var result = await service.AddCartItemAsync(1, 7, 1);

        Assert.Equal(CartAddOutcome.Failed, result.Outcome);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenCartDoesNotExist_ReturnsCartNotFound()
    {
        var (service, _, repository, _) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync((Cart?)null);

        var result = await service.UpdateQuantityAsync(1, 7, 1);

        Assert.Equal(CartQuantityOutcome.CartNotFound, result);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenQuantityExceedsRemainingStock_ReturnsQuantityExceedsStock()
    {
        var cart = new Cart { Items = new List<CartItem> { new() { ProductId = 7, Quantity = 1 } } };
        var (service, products, repository, _) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(cart);
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 5 });
        products.Setup(x => x.GetBatchUsageAsync(5)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 2 });

        var result = await service.UpdateQuantityAsync(1, 7, 3);

        Assert.Equal(CartQuantityOutcome.QuantityExceedsStock, result);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenNoActiveBatch_ReturnsNoActiveBatch()
    {
        var cart = new Cart { Items = new List<CartItem> { new() { ProductId = 7 } } };
        var (service, products, repository, _) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(cart);
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync((ProductBatch?)null);

        var result = await service.UpdateQuantityAsync(1, 7, 1);

        Assert.Equal(CartQuantityOutcome.NoActiveBatch, result);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenItemIsMissing_ReturnsItemNotFound()
    {
        var (service, _, repository, _) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(new Cart { Items = new List<CartItem>() });

        var result = await service.UpdateQuantityAsync(1, 7, 1);

        Assert.Equal(CartQuantityOutcome.ItemNotFound, result);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenStockIsEmpty_ReturnsOutOfStock()
    {
        var cart = new Cart { Items = new List<CartItem> { new() { ProductId = 7, Quantity = 1 } } };
        var (service, products, repository, _) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(cart);
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 5 });
        products.Setup(x => x.GetBatchUsageAsync(5)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 0 });

        var result = await service.UpdateQuantityAsync(1, 7, 1);

        Assert.Equal(CartQuantityOutcome.OutOfStock, result);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenValid_UpdatesQuantityAndActiveBatchId()
    {
        var item = new CartItem { ProductId = 7, Quantity = 1, ProductBatchId = 3 };
        var cart = new Cart { Items = new List<CartItem> { item } };
        var (service, products, repository, cartItems) = CreateService();
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(cart);
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 5 });
        products.Setup(x => x.GetBatchUsageAsync(5)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 4 });
        cartItems.Setup(x => x.UpdateAsync(item)).ReturnsAsync(true);

        var result = await service.UpdateQuantityAsync(1, 7, 3);

        Assert.Equal(CartQuantityOutcome.Updated, result);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(5, item.ProductBatchId);
        cartItems.Verify(x => x.UpdateAsync(item), Times.Once);
    }

    [Fact]
    public async Task MergeGuestCartAsync_CapsExistingQuantityAtRemainingStock()
    {
        var batch = new ProductBatch { Id = 11, Price = 300 };
        var existing = new CartItem { ProductId = 7, Quantity = 2 };
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(batch);
        products.Setup(x => x.GetBatchUsageAsync(11)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 4 });
        repository.Setup(x => x.GetItemAsync(1, 7)).ReturnsAsync(existing);

        await service.MergeGuestCartAsync(1, new[] { new CartItemDto { ProductId = 7, Quantity = 5 } });

        repository.Verify(x => x.SetItemQuantityAsync(1, 7, 4), Times.Once);
        repository.Verify(x => x.AddProductAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task MergeGuestCartAsync_SkipsGuestItemsWithoutAvailableBatchStock()
    {
        var (service, products, repository, _) = CreateService();
        products.Setup(x => x.GetActiveBatchForProduct(7)).ReturnsAsync(new ProductBatch { Id = 11 });
        products.Setup(x => x.GetBatchUsageAsync(11)).ReturnsAsync(new ProductBatchUsageDto { RemainingCount = 0 });

        await service.MergeGuestCartAsync(1, new[] { new CartItemDto { ProductId = 7, Quantity = 1 } });

        repository.Verify(x => x.GetItemAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        repository.Verify(x => x.AddProductAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task GetDisplayItemsAsync_UsesActiveBatchPriceWhenRequested()
    {
        var item = new CartItem
        {
            ProductId = 7,
            Quantity = 2,
            UnitPrice = 100,
            Product = new Product
            {
                ProductName = "Tea",
                ProductBatches = new List<ProductBatch> { new() { IsActive = true, Price = 2500 } }
            }
        };
        var (service, _, _, cartItems) = CreateService();
        cartItems.Setup(x => x.GetCartItemsAsync(1)).ReturnsAsync(new List<CartItem> { item });

        var activePriceResult = await service.GetDisplayItemsAsync(1, true);
        var savedPriceResult = await service.GetDisplayItemsAsync(1, false);

        Assert.Equal(250, Assert.Single(activePriceResult).Price);
        Assert.Equal(100, Assert.Single(savedPriceResult).Price);
    }

    [Fact]
    public async Task CalculateDeliveryPriceAsync_SumsWeightsOfCartItems()
    {
        var cart = new Cart
        {
            Items = new List<CartItem>
            {
                new() { Product = new Product { Weight = 250 } },
                new() { Product = new Product { Weight = 350 } }
            }
        };
        var (service, _, repository, _) = CreateService();
        var province = new Mock<IProvinceService>();
        service = new CartService(repository.Object, new Mock<ICartItemService>().Object,
            new Mock<IProductService>().Object, province.Object);
        repository.Setup(x => x.GetByUserAsync(1)).ReturnsAsync(cart);
        province.Setup(x => x.CalculateShippingPriceAsync(4, 600)).ReturnsAsync(900);

        var result = await service.CalculateDeliveryPriceAsync(1, 4);

        Assert.Equal(900, result);
        province.Verify(x => x.CalculateShippingPriceAsync(4, 600), Times.Once);
    }

    private static (CartService Service, Mock<IProductService> Products, Mock<ICartRepository> Repository,
        Mock<ICartItemService> CartItems) CreateService()
    {
        var repository = new Mock<ICartRepository>();
        var cartItems = new Mock<ICartItemService>();
        var products = new Mock<IProductService>();
        var province = new Mock<IProvinceService>();
        return (new CartService(repository.Object, cartItems.Object, products.Object, province.Object), products, repository, cartItems);
    }
}
