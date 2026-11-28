using Domain.SMS;

namespace Application.Sms;

public interface IUserOtpRepository
{
    Task<UserOtp?> FindValidAsync(string phoneNumber, string code, DateTime atUtc);
    Task<bool> InsertAsync(UserOtp otp);
    Task<bool> MarkUsedAsync(UserOtp otp);
}
