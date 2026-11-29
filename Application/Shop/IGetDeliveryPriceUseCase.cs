using Domain.Delivery;

namespace Application.Shop;

public interface IGetDeliveryPriceUseCase
{
    Task<AloPeykPriceResponse> ExecuteAsync(AloPeykPriceRequest request);
}
