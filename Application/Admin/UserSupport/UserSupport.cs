namespace Application.Admin.UserSupport;

public interface IUserSupportRepository
{
    Task<IReadOnlyList<SupportUserRow>> SearchUsersAsync(string term, CancellationToken cancellationToken = default);
    Task<SupportUserDetails?> GetUserDetailsAsync(int userId, CancellationToken cancellationToken = default);
}

public interface IUserSupportUseCase
{
    Task<IReadOnlyList<SupportUserRow>> SearchAsync(string? term, CancellationToken cancellationToken = default);
    Task<SupportUserDetails?> GetDetailsAsync(int userId, CancellationToken cancellationToken = default);
}

public sealed class UserSupportUseCase : IUserSupportUseCase
{
    private readonly IUserSupportRepository _repository;

    public UserSupportUseCase(IUserSupportRepository repository) => _repository = repository;

    public Task<IReadOnlyList<SupportUserRow>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        var normalized = term?.Trim() ?? string.Empty;
        if (normalized.Length < 2)
            return Task.FromResult<IReadOnlyList<SupportUserRow>>(Array.Empty<SupportUserRow>());

        return _repository.SearchUsersAsync(normalized, cancellationToken);
    }

    public Task<SupportUserDetails?> GetDetailsAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            return Task.FromResult<SupportUserDetails?>(null);

        return _repository.GetUserDetailsAsync(userId, cancellationToken);
    }
}

public sealed class SupportUserRow
{
    public int UserId { get; init; }
    public string? FullName { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public bool IsActive { get; init; }
    public int ProfileCount { get; init; }
    public int DietCount { get; init; }
}

public sealed class SupportUserSearchPage
{
    public string? Term { get; init; }
    public IReadOnlyList<SupportUserRow> Results { get; init; } = Array.Empty<SupportUserRow>();
}

public sealed class SupportUserDetails
{
    public int UserId { get; init; }
    public string? FullName { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public bool IsActive { get; init; }
    public DateTime RegisterDate { get; init; }
    public IReadOnlyList<SupportProfile> Profiles { get; init; } = Array.Empty<SupportProfile>();
    public IReadOnlyList<SupportDietRow> UnassignedDiets { get; init; } = Array.Empty<SupportDietRow>();
}

public sealed class SupportProfile
{
    public int ProfileId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Relationship { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public IReadOnlyList<SupportDietRow> Diets { get; init; } = Array.Empty<SupportDietRow>();
}

public sealed class SupportDietRow
{
    public int UserDietId { get; init; }
    public string DietName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string Status { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public DateTime? PaymentDate { get; init; }
}
