using Domain.Shop;

namespace Application.Shop;

public interface IShipOrderUseCase
{
    Task<ShipOrderResult> Execute(int orderId, DateTime sendDate, string postIdentity);
    Task<ShipOrderResult> MarkDelivered(int orderId);
}

public enum ShipOrderOutcome
{
    Updated,
    NotFound,
    InvalidStatus,
    SaveFailed
}

public sealed record ShipOrderResult(ShipOrderOutcome Outcome, Order? Order = null);
