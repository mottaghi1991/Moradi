using Domain.SMS;
using Microsoft.Extensions.Caching.Memory;

namespace Application.Sms;

public sealed class UserOtpService : IUserOtpService
{
    private readonly IUserOtpRepository _repository;
    private readonly IMemoryCache _cache;

    public UserOtpService(IUserOtpRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public Task<bool> insertAsync(UserOtp userOtp) => _repository.InsertAsync(userOtp);
    public async Task<bool> AcceptCodeAsync(string PhoneNumber, string Code, DateTime EnterTime) =>
        await _repository.FindValidAsync(PhoneNumber, Code, EnterTime) is not null;

    public Task<bool> CanTryAsync(string phoneNumber)
    {
        var count = _cache.GetOrCreate($"User_Try_{phoneNumber}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return 0;
        });
        return Task.FromResult(count < 5);
    }

    public Task IncreaseTryAsync(string phoneNumber)
    {
        var key = $"User_Try_{phoneNumber}";
        _cache.Set(key, _cache.Get<int>(key) + 1, TimeSpan.FromMinutes(10));
        return Task.CompletedTask;
    }

    public Task ResetAsync(string phoneNumber)
    {
        _cache.Remove($"User_Try_{phoneNumber}");
        return Task.CompletedTask;
    }

    public async Task<bool> UseCodeAsync(string PhoneNumber, string Code) =>
        await _repository.FindValidAsync(PhoneNumber, Code, DateTime.UtcNow) is { } otp && await _repository.MarkUsedAsync(otp);
}
