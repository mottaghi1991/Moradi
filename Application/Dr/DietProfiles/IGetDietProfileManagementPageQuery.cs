using Domain.User;

namespace Application.Dr;

public interface IGetDietProfileManagementPageQuery
{
    Task<IReadOnlyList<DietProfile>?> ExecuteAsync(int ownerUserId);
}
