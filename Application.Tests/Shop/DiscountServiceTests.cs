using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class DiscountServiceTests
{
    [Fact]
    public async Task Update_WhenDiscountIsAlreadyUsed_ReturnsErrorAndDoesNotSave()
    {
        var existing = new Discount { Id = 3, Percent = 10, IsUsed = true };
        var repository = new Mock<IDiscountRepository>();
        repository.Setup(x => x.GetByIdAsync(3)).ReturnsAsync(existing);
        var service = new DiscountService(repository.Object);

        var result = await service.update(new Discount { Id = 3, Percent = 25 });

        Assert.NotEqual(0, result.ErrorId);
        Assert.Equal(10, existing.Percent);
        repository.Verify(x => x.UpdateAsync(It.IsAny<Discount>()), Times.Never);
    }

    [Fact]
    public async Task Update_WhenDiscountIsUnused_UpdatesAllowedFieldsOnExistingRecord()
    {
        var existing = new Discount { Id = 3, Percent = 10, IsDeleted = false, Code = "KEEP" };
        var repository = new Mock<IDiscountRepository>();
        repository.Setup(x => x.GetByIdAsync(3)).ReturnsAsync(existing);
        repository.Setup(x => x.UpdateAsync(existing)).ReturnsAsync(existing);
        var service = new DiscountService(repository.Object);

        var result = await service.update(new Discount { Id = 3, Percent = 25, IsDeleted = true, Code = "CHANGE" });

        Assert.Equal(25, existing.Percent);
        Assert.True(existing.IsDeleted);
        Assert.Equal("KEEP", existing.Code);
        Assert.Equal(0, result.ErrorId);
        repository.Verify(x => x.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task DeactiveCode_WhenOrderHasDiscount_MarksItUsed()
    {
        var discount = new Discount { Id = 3, OrderId = 9, IsUsed = false };
        var repository = new Mock<IDiscountRepository>();
        repository.Setup(x => x.GetByOrderIdAsync(9)).ReturnsAsync(discount);
        repository.Setup(x => x.UpdateAsync(discount)).ReturnsAsync(discount);
        var service = new DiscountService(repository.Object);

        var result = await service.DeactiveCode(9);

        Assert.True(result);
        Assert.True(discount.IsUsed);
        repository.Verify(x => x.UpdateAsync(discount), Times.Once);
    }

    [Fact]
    public async Task Delete_MarksDiscountDeletedAndStoresDeletionTime()
    {
        var discount = new Discount { Id = 3, IsDeleted = false };
        var repository = new Mock<IDiscountRepository>();
        repository.Setup(x => x.UpdateAsync(discount)).ReturnsAsync(discount);
        var service = new DiscountService(repository.Object);

        var result = await service.Delete(discount);

        Assert.True(discount.IsDeleted);
        Assert.NotNull(discount.DeleteTime);
        Assert.Equal(0, result.ErrorId);
    }
}
