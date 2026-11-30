namespace Application.Admin.UserSupport;

public sealed class UserSupportService : IUserSupportService
{
    private readonly IUserSupportRepository _repository;

    public UserSupportService(IUserSupportRepository repository) => _repository = repository;

    public Task<IReadOnlyList<SupportUserRow>> SearchUsersAsync(string term, CancellationToken cancellationToken = default)
        => _repository.SearchUsersAsync(term, cancellationToken);

    public Task<SupportUserDetails?> GetUserDetailsAsync(int userId, CancellationToken cancellationToken = default)
        => _repository.GetUserDetailsAsync(userId, cancellationToken);
}
