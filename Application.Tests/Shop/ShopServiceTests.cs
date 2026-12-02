using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ShopServiceTests
{
    [Fact]
    public async Task CartItemService_RemoveFromCartAsync_WhenItemIsMissing_ReturnsFalseWithoutDeleting()
    {
        var repository = new Mock<ICartItemRepository>();
        repository.Setup(x => x.GetForUserAndProductAsync(2, 7)).ReturnsAsync((CartItem?)null);
        var service = new CartItemService(repository.Object);

        var result = await service.RemoveFromCartAsync(2, 7);

        Assert.False(result);
        repository.Verify(x => x.DeleteAsync(It.IsAny<CartItem>()), Times.Never);
    }

    [Fact]
    public async Task CartItemService_RemoveFromCartAsync_WhenItemExists_DeletesThatItem()
    {
        var item = new CartItem { ProductId = 7 };
        var repository = new Mock<ICartItemRepository>();
        repository.Setup(x => x.GetForUserAndProductAsync(2, 7)).ReturnsAsync(item);
        repository.Setup(x => x.DeleteAsync(item)).ReturnsAsync(true);
        var service = new CartItemService(repository.Object);

        var result = await service.RemoveFromCartAsync(2, 7);

        Assert.True(result);
        repository.Verify(x => x.DeleteAsync(item), Times.Once);
    }

    [Fact]
    public async Task OrderService_GetPagedOrdersAsync_MapsRowsCountAndFilterValues()
    {
        var orders = new[] { new Order { Id = 4 } };
        var repository = new Mock<IOrderRepository>();
        repository.Setup(x => x.GetPageAsync(3, "paid", "Ali", "0912", 2, 20))
            .ReturnsAsync(((IReadOnlyList<Order>)orders, 37));
        var service = new OrderService(repository.Object);

        var result = await service.GetPagedOrdersAsync(3, "paid", "Ali", "0912", 2, 20);

        Assert.Equal(orders, result.bjects);
        Assert.Equal(37, result.TotalCount);
        Assert.Equal(2, result.pageNumber);
        Assert.Equal(20, result.pageSize);
        Assert.Equal(3, result.userId);
        Assert.Equal("paid", result.paymentStatus);
        Assert.Equal("Ali", result.fullName);
        Assert.Equal("0912", result.mobile);
    }

    [Fact]
    public async Task CategoryService_Delete_RequestsSoftDeleteWithCurrentTime()
    {
        DateTime? deletedAt = null;
        var repository = new Mock<ICategoryRepository>();
        repository.Setup(x => x.SoftDeleteAsync(8, It.IsAny<DateTime>()))
            .Callback<int, DateTime>((_, date) => deletedAt = date)
            .ReturnsAsync(true);
        var service = new CategoryService(repository.Object);
        var before = DateTime.Now;

        var result = await service.Delete(8);

        var after = DateTime.Now;
        Assert.True(result);
        Assert.InRange(deletedAt!.Value, before, after);
    }
}
