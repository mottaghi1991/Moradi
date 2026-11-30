using Application.Delivery;
using Domain.Delivery;

namespace Application.Shop;

public sealed class GetDeliveryPriceUseCase : IGetDeliveryPriceUseCase
{
    private readonly IDelivery _delivery;

    public GetDeliveryPriceUseCase(IDelivery delivery) => _delivery = delivery;

    public Task<AloPeykPriceResponse> ExecuteAsync(AloPeykPriceRequest request) => _delivery.GetPriceAsync(request);
}
