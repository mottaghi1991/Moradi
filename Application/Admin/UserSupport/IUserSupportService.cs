namespace Application.Admin.UserSupport;

public interface IUserSupportService
{
    Task<IReadOnlyList<SupportUserRow>> SearchUsersAsync(string term, CancellationToken cancellationToken = default);
    Task<SupportUserDetails?> GetUserDetailsAsync(int userId, CancellationToken cancellationToken = default);
}
