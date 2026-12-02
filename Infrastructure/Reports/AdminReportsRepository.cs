using Application.Admin.Reports;
using Infrastructure.Persistence;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Reports;

public sealed partial class AdminReportsRepository : IAdminReportsRepository
{
    private const string SelfRelationship = "\u062E\u0648\u062F\u0645";
    private static readonly int[] MaritalStatusQuestionIds = [9, 43, 67, 91];
    private readonly MyContext _context;

    public AdminReportsRepository(MyContext context) => _context = context;

    public async Task<AdminReportsSnapshot> GetSnapshotAsync(DateTime? fromInclusive, DateTime? toExclusive, DateTime now)
    {
        var allDiets = _context.UserDiet.AsNoTracking().Where(x => !x.IsDeleted);
        var diets = allDiets;

        if (fromInclusive.HasValue)
        {
            diets = diets.Where(x => x.CreateAt >= fromInclusive.Value);
        }
        if (toExclusive.HasValue)
        {
            diets = diets.Where(x => x.CreateAt < toExclusive.Value);
        }

        var paidDiets = allDiets.Where(x => x.PaymentDate != null &&
            (x.Status == UserDietstatus.Pay || x.Status == UserDietstatus.send));
        if (fromInclusive.HasValue)
            paidDiets = paidDiets.Where(x => x.PaymentDate >= fromInclusive.Value);
        if (toExclusive.HasValue)
            paidDiets = paidDiets.Where(x => x.PaymentDate < toExclusive.Value);
        var dietPaymentSummary = await paidDiets.GroupBy(_ => 1).Select(group => new
        {
            Revenue = group.Sum(x => (decimal?)x.Amount) ?? 0m,
            Count = group.Count()
        }).SingleOrDefaultAsync();

        var orders = _context.Set<Domain.Shop.Order>().AsNoTracking().Where(x => !x.IsDeleted);
        var paidOrders = orders.Where(x => x.PaymentDate != null &&
            (x.Status == OrderStatus.Paid || x.Status == OrderStatus.Shipped || x.Status == OrderStatus.Delivered));
        if (fromInclusive.HasValue)
            paidOrders = paidOrders.Where(x => x.PaymentDate >= fromInclusive.Value);
        if (toExclusive.HasValue)
            paidOrders = paidOrders.Where(x => x.PaymentDate < toExclusive.Value);
        var shopPaymentSummary = await paidOrders.GroupBy(_ => 1).Select(group => new
        {
            Revenue = group.Sum(x => (decimal?)x.TotalAmount) ?? 0m,
            Count = group.Count(),
            ProductRevenue = group.Sum(x => (decimal?)x.Amount) ?? 0m,
            ShippingCollected = group.Sum(x => (decimal?)x.SendPrice) ?? 0m,
            DiscountEstimate = group.Sum(x => (decimal?)(x.Amount + x.SendPrice > x.TotalAmount
                ? x.Amount + x.SendPrice - x.TotalAmount
                : 0m)) ?? 0m
        }).SingleOrDefaultAsync();

        var dietTransactions = await paidDiets
            .OrderByDescending(x => x.PaymentDate)
            .Take(50)
            .Select(x => new AdminFinancialTransaction
            {
                PaidAt = x.PaymentDate!.Value,
                IsDiet = true,
                Id = x.Id,
                CustomerName = x.User.FullName ?? x.User.UserName,
                PaymentReference = x.PaymentRefId,
                Amount = x.Amount
            }).ToListAsync();
        var shopTransactions = await paidOrders
            .OrderByDescending(x => x.PaymentDate)
            .Take(50)
            .Select(x => new AdminFinancialTransaction
            {
                PaidAt = x.PaymentDate!.Value,
                IsDiet = false,
                Id = x.Id,
                CustomerName = x.User.FullName ?? x.User.UserName,
                PaymentReference = x.PaymentRefId,
                Amount = x.TotalAmount
            }).ToListAsync();
        var recentTransactions = dietTransactions.Concat(shopTransactions)
            .OrderByDescending(x => x.PaidAt)
            .Take(50)
            .ToList();

        var periodSummary = await diets.GroupBy(_ => 1).Select(group => new
        {
            FormCount = group.Count(),
            WaitingPaymentCount = group.Count(x => x.Status == UserDietstatus.FillForm),
            WaitingDeliveryCount = group.Count(x => x.Status == UserDietstatus.Pay),
            SentCount = group.Count(x => x.Status == UserDietstatus.send),
            SelfCount = group.Count(x => x.ProfileId != null && x.Profile != null && x.Profile.Relationship == SelfRelationship),
            OtherProfileCount = group.Count(x => x.ProfileId != null && x.Profile != null && x.Profile.Relationship != SelfRelationship),
            LegacyProfileCount = group.Count(x => x.ProfileId == null || x.Profile == null)
        }).SingleOrDefaultAsync();

        var currentDiets = _context.UserDiet.AsNoTracking().Where(x => !x.IsDeleted);
        var backlogSummary = await currentDiets.GroupBy(_ => 1).Select(group => new
        {
            UnpaidCount = group.Count(x => x.Status == UserDietstatus.FillForm),
            UnpaidAmount = group.Sum(x => x.Status == UserDietstatus.FillForm ? x.Amount : 0m),
            UnpaidOlderThanTwoDaysCount = group.Count(x => x.Status == UserDietstatus.FillForm && x.CreateAt < now.AddDays(-2)),
            DeliveryQueueCount = group.Count(x => x.Status == UserDietstatus.Pay)
        }).SingleOrDefaultAsync();

        var pendingShopOrders = orders.Where(x => x.Status == OrderStatus.Pending);
        var pendingShopCount = await pendingShopOrders.CountAsync();
        var pendingShopAmount = await pendingShopOrders.SumAsync(x => (decimal?)x.TotalAmount) ?? 0m;
        var cancelledShopOrders = orders.Where(x => x.Status == OrderStatus.Cancelled);
        var cancelledShopCount = await cancelledShopOrders.CountAsync();
        var cancelledShopAmount = await cancelledShopOrders.SumAsync(x => (decimal?)x.TotalAmount) ?? 0m;

        var oldestUnpaid = await currentDiets.Where(x => x.Status == UserDietstatus.FillForm)
            .OrderByDescending(x => x.CreateAt)
            .ThenByDescending(x => x.Id)
            .Take(15)
            .Select(x => new AdminReportDietRow
            {
                Id = x.Id,
                OwnerName = x.User.FullName ?? x.User.UserName,
                RecipientName = x.Profile != null ? x.Profile.FullName : (x.User.FullName ?? x.User.UserName),
                DietName = x.diet.Name,
                CreatedAt = x.CreateAt,
                Amount = x.Amount
            }).ToListAsync();

        var deliveryQueue = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Status == UserDietstatus.Pay)
            .OrderBy(x => x.PaymentDate ?? x.CreateAt)
            .Take(15)
            .Select(x => new AdminReportDietRow
            {
                Id = x.Id,
                OwnerName = x.User.FullName ?? x.User.UserName,
                RecipientName = x.Profile != null ? x.Profile.FullName : (x.User.FullName ?? x.User.UserName),
                DietName = x.diet.Name,
                CreatedAt = x.PaymentDate ?? x.CreateAt,
                Amount = x.Amount
            }).ToListAsync();

        var dietRecipientCounts = await _context.Diets.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(diet => new AdminReportDietCountRow
            {
                DietName = diet.Name,
                RecipientCount = _context.UserDiet.AsNoTracking()
                    .Where(x => !x.IsDeleted && x.DietId == diet.Id && x.Status == UserDietstatus.send)
                    .Select(x => x.ProfileId.HasValue ? x.ProfileId.Value : -x.UserId)
                    .Distinct()
                    .Count()
            }).ToListAsync();

        var topDietRecipients = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Status == UserDietstatus.send)
            .Select(x => new
            {
                RecipientKey = x.Profile != null && x.Profile.Relationship != SelfRelationship
                    ? x.ProfileId!.Value
                    : -x.UserId,
                RecipientName = x.Profile != null
                    ? x.Profile.FullName
                    : (x.User.FullName ?? x.User.UserName)
            })
            .GroupBy(x => new { x.RecipientKey, x.RecipientName })
            .Select(group => new AdminReportTopDietRecipientRow
            {
                RecipientName = group.Key.RecipientName,
                DietCount = group.Count()
            })
            .OrderByDescending(x => x.DietCount)
            .ThenBy(x => x.RecipientName)
            .Take(10)
            .ToListAsync();

        return new AdminReportsSnapshot
        {
            DietRevenue = dietPaymentSummary?.Revenue ?? 0m,
            DietPaidCount = dietPaymentSummary?.Count ?? 0,
            ShopRevenue = shopPaymentSummary?.Revenue ?? 0m,
            ShopPaidCount = shopPaymentSummary?.Count ?? 0,
            ShopProductRevenue = shopPaymentSummary?.ProductRevenue ?? 0m,
            ShopShippingCollected = shopPaymentSummary?.ShippingCollected ?? 0m,
            ShopDiscountEstimate = shopPaymentSummary?.DiscountEstimate ?? 0m,
            PendingDietAmount = backlogSummary?.UnpaidAmount ?? 0m,
            PendingDietCount = backlogSummary?.UnpaidCount ?? 0,
            PendingShopAmount = pendingShopAmount,
            PendingShopCount = pendingShopCount,
            CancelledShopCount = cancelledShopCount,
            CancelledShopAmount = cancelledShopAmount,
            RecentTransactions = recentTransactions,
            DietFormCount = periodSummary?.FormCount ?? 0,
            DietWaitingPaymentCount = periodSummary?.WaitingPaymentCount ?? 0,
            DietWaitingDeliveryCount = periodSummary?.WaitingDeliveryCount ?? 0,
            DietSentCount = periodSummary?.SentCount ?? 0,
            CurrentDietDeliveryQueueCount = backlogSummary?.DeliveryQueueCount ?? 0,
            SelfDietCount = periodSummary?.SelfCount ?? 0,
            OtherProfileDietCount = periodSummary?.OtherProfileCount ?? 0,
            LegacyProfileDietCount = periodSummary?.LegacyProfileCount ?? 0,
            CurrentUnpaidDietCount = backlogSummary?.UnpaidCount ?? 0,
            UnpaidOlderThanTwoDaysCount = backlogSummary?.UnpaidOlderThanTwoDaysCount ?? 0,
            OldestUnpaidDiets = oldestUnpaid,
            DeliveryQueue = deliveryQueue,
            DietRecipientCounts = dietRecipientCounts,
            TopDietRecipients = topDietRecipients
        };
    }

    public async Task<AdminReportsChartData> GetChartDataAsync(DateTime fromInclusive, DateTime toExclusive)
    {
        var dietRevenue = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted && x.PaymentDate.HasValue
                && x.PaymentDate >= fromInclusive && x.PaymentDate < toExclusive
                && (x.Status == UserDietstatus.Pay || x.Status == UserDietstatus.send))
            .GroupBy(x => x.PaymentDate!.Value.Date)
            .Select(group => new AdminReportDailyAmount
            {
                Date = group.Key,
                Amount = group.Sum(x => x.Amount)
            }).ToListAsync();

        var shopRevenue = await _context.Set<Domain.Shop.Order>().AsNoTracking()
            .Where(x => !x.IsDeleted && x.PaymentDate.HasValue
                && x.PaymentDate >= fromInclusive && x.PaymentDate < toExclusive
                && (x.Status == OrderStatus.Paid || x.Status == OrderStatus.Shipped || x.Status == OrderStatus.Delivered))
            .GroupBy(x => x.PaymentDate!.Value.Date)
            .Select(group => new AdminReportDailyAmount
            {
                Date = group.Key,
                Amount = group.Sum(x => x.TotalAmount)
            }).ToListAsync();

        var requests = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted && x.CreateAt >= fromInclusive && x.CreateAt < toExclusive)
            .GroupBy(x => x.CreateAt.Date)
            .Select(group => new AdminReportDailyRequestCount
            {
                Date = group.Key,
                Count = group.Count(),
                WaitingPayment = group.Count(x => x.Status == UserDietstatus.FillForm),
                WaitingDelivery = group.Count(x => x.Status == UserDietstatus.Pay),
                Sent = group.Count(x => x.Status == UserDietstatus.send)
            }).ToListAsync();

        return new AdminReportsChartData
        {
            DietRevenue = dietRevenue,
            ShopRevenue = shopRevenue,
            Requests = requests
        };
    }

    public async Task<AdminStagePeopleSummary> GetStagePeopleSummaryAsync()
    {
        var recipientRows = await _context.UserDiet.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Select(x => new
            {
                x.UserId,
                x.ProfileId,
                IsProfileRecipient = x.ProfileId.HasValue && x.Profile != null
                    && x.Profile.Relationship != SelfRelationship,
                RecipientId = x.ProfileId.HasValue && x.Profile != null
                    && x.Profile.Relationship != SelfRelationship ? x.ProfileId.Value : x.UserId,
                Gender = x.ProfileId.HasValue && x.Profile != null
                    && x.Profile.Relationship != SelfRelationship ? x.Profile.Gender : x.User.gender,
                x.Status,
                x.CreateAt
            }).ToListAsync();

        var recipients = recipientRows
            .GroupBy(x => (x.IsProfileRecipient, x.RecipientId))
            .Select(group => new
            {
                HasSentDiet = group.Any(row => row.Status == UserDietstatus.send),
                Gender = group.OrderByDescending(row => row.CreateAt).Select(row => row.Gender).First()
            })
            .ToList();

        var maritalAnswers = await _context.userAnswers.AsNoTracking()
            .Where(answer => !answer.IsDeleted
                && MaritalStatusQuestionIds.Contains(answer.QuestionId)
                && !answer.userDiet.IsDeleted)
            .Select(answer => answer.Answer)
            .ToListAsync();

        static string NormalizeMaritalAnswer(string? answer) => (answer ?? string.Empty)
            .Trim()
            .Replace("\u200c", string.Empty)
            .Replace('ي', 'ی')
            .Replace('ك', 'ک');

        var normalizedAnswers = maritalAnswers.Select(NormalizeMaritalAnswer).ToList();
        var marriedAnswers = normalizedAnswers.Count(answer => answer is "متاهل" or "متأهل");
        var singleAnswers = normalizedAnswers.Count(answer => answer == "مجرد");

        return new AdminStagePeopleSummary
        {
            TotalRecipients = recipients.Count,
            RecipientsWithSentDiet = recipients.Count(recipient => recipient.HasSentDiet),
            RecipientsWithoutSentDiet = recipients.Count(recipient => !recipient.HasSentDiet),
            MenRecipients = recipients.Count(recipient => recipient.Gender == Gender.man),
            WomenRecipients = recipients.Count(recipient => recipient.Gender == Gender.woman),
            UnknownGenderRecipients = recipients.Count(recipient => !Enum.IsDefined(recipient.Gender)),
            MarriedAnswers = marriedAnswers,
            SingleAnswers = singleAnswers,
            OtherMaritalAnswers = normalizedAnswers.Count - marriedAnswers - singleAnswers
        };
    }
}
