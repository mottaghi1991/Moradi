using Application.Delivery;
using Application.Shop;
using Domain.Delivery;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class ShopAdapterServiceTests
{
    [Fact]
    public async Task GetDeliveryPriceUseCase_ForwardsRequestAndReturnsProviderResponse()
    {
        var request = new AloPeykPriceRequest();
        var response = new AloPeykPriceResponse { Status = "success" };
        var delivery = new Mock<IDelivery>();
        delivery.Setup(x => x.GetPriceAsync(request)).ReturnsAsync(response);
        var useCase = new GetDeliveryPriceUseCase(delivery.Object);

        var result = await useCase.ExecuteAsync(request);

        Assert.Same(response, result);
        delivery.Verify(x => x.GetPriceAsync(request), Times.Once);
    }

    [Fact]
    public async Task OrderItemService_ReturnsCommittedQuantityAndBatchItems()
    {
        IReadOnlyList<OrderItem> allItems = new List<OrderItem> { new() { Id = 1, ProductBatchId = 4 } };
        IReadOnlyList<OrderItem> paidItems = new List<OrderItem> { new() { Id = 2, ProductBatchId = 4 } };
        var repository = new Mock<IOrderItemRepository>();
        repository.Setup(x => x.GetCommittedQuantityByBatchAsync(4)).ReturnsAsync(3);
        repository.Setup(x => x.GetByBatchAsync(4)).ReturnsAsync(allItems);
        repository.Setup(x => x.GetCommittedByBatchAsync(4)).ReturnsAsync(paidItems);
        var service = new OrderItemService(repository.Object);

        var count = await service.GetSumOrderItembyBatchId(4);
        var resultAll = await service.GetAllByBatchId(4);
        var resultPaid = await service.GetAllPaidItemByBatchId(4);

        Assert.Equal(3, count);
        Assert.Same(allItems, resultAll);
        Assert.Same(paidItems, resultPaid);
    }
}
