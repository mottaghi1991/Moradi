using Domain.Dr;

namespace Application.Dr;

public sealed class ShowLastDietQuery : IShowLastDietQuery
{
    private readonly IUserDiet _userDiets;

    public ShowLastDietQuery(IUserDiet userDiets) => _userDiets = userDiets;

    public async Task<IReadOnlyList<UserDiet>> GetOrdersAsync(int userId, int dietId, int? profileId, string? recipientName)
    {
        var orders = await _userDiets.GetAllDietsByUserIdAndDietId(userId, dietId, profileId, recipientName);
        return orders.OrderByDescending(order => order.CreateAt).ToList();
    }
}
