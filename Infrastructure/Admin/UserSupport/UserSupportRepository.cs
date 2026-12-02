using Application.Admin.UserSupport;
using Infrastructure.Persistence;
using Domain;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Admin.UserSupport;

public sealed class UserSupportRepository : IUserSupportRepository
{
    private readonly MyContext _context;

    public UserSupportRepository(MyContext context) => _context = context;

    public async Task<IReadOnlyList<SupportUserRow>> SearchUsersAsync(string term, CancellationToken cancellationToken = default)
    {
        var users = _context.MyUser.AsNoTracking().AsQueryable();
        if (int.TryParse(term, out var userId))
        {
            users = users.Where(x => x.ItUserId == userId ||
                (x.UserName != null && x.UserName.Contains(term)) ||
                (x.FullName != null && x.FullName.Contains(term)));
        }
        else
        {
            users = users.Where(x =>
                (x.UserName != null && x.UserName.Contains(term)) ||
                (x.FullName != null && x.FullName.Contains(term)) ||
                (x.Email != null && x.Email.Contains(term)));
        }

        return await users
            .OrderBy(x => x.FullName)
            .Take(30)
            .Select(x => new SupportUserRow
            {
                UserId = x.ItUserId,
                FullName = x.FullName,
                Mobile = x.UserName,
                Email = x.Email,
                IsActive = x.IsActive,
                ProfileCount = x.DietProfiles.Count(p => p.IsActive),
                DietCount = x.UserDiets.Count(d => !d.IsDeleted)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SupportUserDetails?> GetUserDetailsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.MyUser.AsNoTracking()
            .Where(x => x.ItUserId == userId)
            .Select(x => new
            {
                x.ItUserId,
                x.FullName,
                x.UserName,
                x.Email,
                x.IsActive,
                x.RegisterDate
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
            return null;

        var profiles = await _context.DietProfiles.AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.FullName,
                x.Relationship,
                x.IsActive
            })
            .ToListAsync(cancellationToken);

        var diets = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted && x.UserId == userId)
            .OrderByDescending(x => x.CreateAt)
            .Select(x => new SupportDietSource
            {
                UserDietId = x.Id,
                ProfileId = x.ProfileId,
                DietName = x.diet == null ? "رژیم حذف‌شده یا نامشخص" : x.diet.Name,
                CreatedAt = x.CreateAt,
                Status = x.Status,
                Amount = x.Amount,
                PaymentDate = x.PaymentDate
            })
            .ToListAsync(cancellationToken);

        return new SupportUserDetails
        {
            UserId = user.ItUserId,
            FullName = user.FullName,
            Mobile = user.UserName,
            Email = user.Email,
            IsActive = user.IsActive,
            RegisterDate = user.RegisterDate,
            Profiles = profiles.Select(profile => new SupportProfile
            {
                ProfileId = profile.Id,
                FullName = profile.FullName,
                Relationship = profile.Relationship,
                IsActive = profile.IsActive,
                Diets = diets.Where(diet => diet.ProfileId == profile.Id).Select(ToRow).ToList()
            }).ToList(),
            UnassignedDiets = diets
                .Where(diet => !diet.ProfileId.HasValue || profiles.All(profile => profile.Id != diet.ProfileId.Value))
                .Select(ToRow)
                .ToList()
        };
    }

    private static SupportDietRow ToRow(SupportDietSource source) => new()
    {
        UserDietId = source.UserDietId,
        DietName = source.DietName,
        CreatedAt = source.CreatedAt,
        Status = source.Status switch
        {
            UserDietstatus.FillForm => "تکمیل فرم / در انتظار پرداخت",
            UserDietstatus.Pay => "پرداخت شده / در انتظار ارسال",
            UserDietstatus.send => "ارسال شده",
            _ => "نامشخص"
        },
        Amount = source.Amount,
        PaymentDate = source.PaymentDate
    };

    private sealed class SupportDietSource
    {
        public int UserDietId { get; init; }
        public int? ProfileId { get; init; }
        public string DietName { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public UserDietstatus Status { get; init; }
        public decimal Amount { get; init; }
        public DateTime? PaymentDate { get; init; }
    }
}
