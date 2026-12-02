using Application.Sms;
using Infrastructure.Persistence;
using Domain.SMS;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Sms;

public sealed class UserOtpRepository : IUserOtpRepository
{
    private readonly MyContext _context;
    public UserOtpRepository(MyContext context) => _context = context;

    public Task<UserOtp?> FindValidAsync(string phoneNumber, string code, DateTime atUtc) =>
        _context.UserOtps.Where(x => x.PhoneNumber == phoneNumber && x.Code == code && !x.IsUsed && x.ExpireAt > atUtc)
            .OrderByDescending(x => x.CreateAt).FirstOrDefaultAsync();

    public async Task<bool> InsertAsync(UserOtp otp)
    {
        _context.UserOtps.Add(otp);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> MarkUsedAsync(UserOtp otp)
    {
        otp.IsUsed = true;
        return await _context.SaveChangesAsync() > 0;
    }
}
