using Domain.Dr;

namespace Application.Dr;

public interface IShowLastDietQuery
{
    Task<IReadOnlyList<UserDiet>> GetOrdersAsync(int userId, int dietId, int? profileId, string? recipientName);
}
