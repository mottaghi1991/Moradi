using Application.Legacy.Dto.Shop.ProductDto;
using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ProductServiceTests
{
    [Fact]
    public async Task GetShowProductDetailVmByProductId_UsesEarliestActiveBatchAndSubtractsSoldItems()
    {
        var product = new Product
        {
            ProductName = "Tea",
            ProductBatches = new List<ProductBatch>
            {
                new() { Id = 20, IsActive = true, Price = 300, Stock = 10, CreateDate = new DateTime(2026, 2, 1) },
                new() { Id = 10, IsActive = true, Price = 250, Stock = 8, CreateDate = new DateTime(2026, 1, 1) },
                new() { Id = 5, IsActive = false, Price = 100, Stock = 99, CreateDate = new DateTime(2025, 1, 1) }
            }
        };
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(product);
        repository.Setup(x => x.GetImagesAsync(7)).ReturnsAsync(Array.Empty<ProductImage>());
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(10)).ReturnsAsync(3);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.GetShowProductDetailVmByProductId(7);

        Assert.Equal("Tea", result.ProductName);
        Assert.Equal(250, result.Price);
        Assert.Equal(5, result.Stock);
        orderItems.Verify(x => x.GetSumOrderItembyBatchId(10), Times.Once);
    }

    [Fact]
    public async Task GetShowProductDetailVmByProductId_WhenNoActiveBatch_ReturnsZeroPriceAndStock()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetByIdAsync(9)).ReturnsAsync(new Product { ProductBatches = new List<ProductBatch>() });
        repository.Setup(x => x.GetImagesAsync(9)).ReturnsAsync(Array.Empty<ProductImage>());
        var orderItems = new Mock<IOrderItemService>();
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.GetShowProductDetailVmByProductId(9);

        Assert.Equal(0, result.Price);
        Assert.Equal(0, result.Stock);
        orderItems.Verify(x => x.GetSumOrderItembyBatchId(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetBatchUsageAsync_WhenSoldExceedsInitialStock_ClampsRemainingToZero()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetBatchByIdAsync(4)).ReturnsAsync(new ProductBatch { Id = 4, Stock = 5 });
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(4)).ReturnsAsync(8);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.GetBatchUsageAsync(4);

        Assert.NotNull(result);
        Assert.Equal(5, result.InitialStock);
        Assert.Equal(8, result.SoldCount);
        Assert.Equal(0, result.RemainingCount);
    }

    [Fact]
    public async Task GetBatchUsageAsync_WhenBatchIsMissing_ReturnsNullWithoutCheckingSales()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetBatchByIdAsync(4)).ReturnsAsync((ProductBatch?)null);
        var orderItems = new Mock<IOrderItemService>();
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.GetBatchUsageAsync(4);

        Assert.Null(result);
        orderItems.Verify(x => x.GetSumOrderItembyBatchId(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetStockAsync_WhenNoActiveBatch_ReturnsZero()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetActiveBatchAsync(7)).ReturnsAsync((ProductBatch?)null);
        var service = new ProductService(repository.Object, new Mock<IOrderItemService>().Object);

        var result = await service.GetStockAsync(7);

        Assert.Equal(0, result);
    }

    [Fact]
    public async Task GetStockAsync_SubtractsCommittedSalesAndClampsAtZero()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetActiveBatchAsync(7)).ReturnsAsync(new ProductBatch { Id = 12, Stock = 4 });
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(12)).ReturnsAsync(6);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.GetStockAsync(7);

        Assert.Equal(0, result);
    }

    [Fact]
    public async Task GetBatchesForProductAsync_AddsSoldAndRemainingCountsToEachBatch()
    {
        IReadOnlyList<ProductBatch> batches = new List<ProductBatch>
        {
            new() { Id = 2, ProductID = 7, Stock = 10, IsActive = true },
            new() { Id = 3, ProductID = 7, Stock = 5, IsActive = false }
        };
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetBatchesAsync(7)).ReturnsAsync(batches);
        repository.Setup(x => x.GetBatchByIdAsync(2)).ReturnsAsync(batches[0]);
        repository.Setup(x => x.GetBatchByIdAsync(3)).ReturnsAsync(batches[1]);
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(2)).ReturnsAsync(4);
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(3)).ReturnsAsync(8);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = (await service.GetBatchesForProductAsync(7)).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(4, result[0].Sold);
        Assert.Equal(6, result[0].Remain);
        Assert.Equal(8, result[1].Sold);
        Assert.Equal(0, result[1].Remain);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenProductExists_SoftDeletesIt()
    {
        var product = new Product { Id = 7, IsDeleted = false };
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(product);
        repository.Setup(x => x.UpdateAsync(product)).ReturnsAsync(product);
        var service = new ProductService(repository.Object, new Mock<IOrderItemService>().Object);

        var result = await service.DeleteProductAsync(7);

        Assert.True(result);
        Assert.True(product.IsDeleted);
        Assert.NotNull(product.DeleteTime);
    }

    [Fact]
    public async Task DeleteProductAsync_WhenProductIsMissing_ReturnsNullWithoutUpdating()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetByIdAsync(7)).ReturnsAsync((Product?)null);
        var service = new ProductService(repository.Object, new Mock<IOrderItemService>().Object);

        var result = await service.DeleteProductAsync(7);

        Assert.Null(result);
        repository.Verify(x => x.UpdateAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task DeactivateBatchAsync_WhenStockRemains_DoesNotDeactivateBatch()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetBatchByIdAsync(4)).ReturnsAsync(new ProductBatch { Id = 4, Stock = 5, IsActive = true });
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(4)).ReturnsAsync(2);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.DeactivateBatchAsync(4);

        Assert.False(result);
        repository.Verify(x => x.UpdateBatchAsync(It.IsAny<ProductBatch>()), Times.Never);
    }

    [Fact]
    public async Task DeactivateBatchAsync_WhenBatchIsSoldOut_DeactivatesIt()
    {
        var batch = new ProductBatch { Id = 4, Stock = 5, IsActive = true };
        var repository = new Mock<IProductRepository>();
        repository.Setup(x => x.GetBatchByIdAsync(4)).ReturnsAsync(batch);
        repository.Setup(x => x.UpdateBatchAsync(batch)).ReturnsAsync(batch);
        var orderItems = new Mock<IOrderItemService>();
        orderItems.Setup(x => x.GetSumOrderItembyBatchId(4)).ReturnsAsync(5);
        var service = new ProductService(repository.Object, orderItems.Object);

        var result = await service.DeactivateBatchAsync(4);

        Assert.True(result);
        Assert.False(batch.IsActive);
    }
}
