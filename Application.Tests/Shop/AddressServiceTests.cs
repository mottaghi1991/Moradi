using Application.Shop;
using Domain.Shop;
using Moq;
using Xunit;

namespace Application.Tests.Shop;

public sealed class AddressServiceTests
{
    [Fact]
    public async Task GetUserAddressesPageAsync_CombinesProvincesAndRegularUserAddresses()
    {
        var provinces = new[] { new Province { Id = 2 } };
        var addresses = new[] { new ShippingAddres { Id = 9, UserId = 4 } };
        var repository = new Mock<IAddressRepository>();
        var provinceService = new Mock<IProvinceService>();
        repository.Setup(x => x.GetForUserAsync(4, false)).ReturnsAsync(addresses);
        provinceService.Setup(x => x.GetAll()).ReturnsAsync(provinces);
        var service = new AddressService(repository.Object, provinceService.Object);

        var result = await service.GetUserAddressesPageAsync(4);

        Assert.Same(provinces, result.Provinces);
        Assert.Same(addresses, result.Addresses.OldAddress);
        Assert.Null(result.Addresses.NewAddress);
        repository.Verify(x => x.GetForUserAsync(4, false), Times.Once);
    }
}
