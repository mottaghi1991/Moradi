using Application.Legacy.Dto.ViewModel.Admin;

namespace Application.Admin.Reports;

public interface IAdminReportsUseCase
{
    Task<AdminReportsViewModel> GetAsync(string? from, string? to);
    Task<AdminReportsViewModel> GetFinancialAsync(string? from, string? to);
    Task<AdminReportsChartViewModel> GetChartAsync(string? from, string? to);
    Task<AdminStagesReportViewModel> GetStagesAsync();
    Task<RecipientAnalytics> GetRecipientAnalyticsAsync(StageFilter filter);
}

public sealed class AdminReportsUseCase : IAdminReportsUseCase
{
    private readonly IAdminReportsService _reports;

    public AdminReportsUseCase(IAdminReportsService reports) => _reports = reports;

    public async Task<AdminReportsViewModel> GetAsync(string? from, string? to)
    {
        var range = ResolveRange(from, to);

        var snapshot = await _reports.GetSnapshotAsync(range.From, range.To.AddDays(1), DateTime.Now);
        return new AdminReportsViewModel
        {
            From = range.From,
            To = range.To,
            DateRangeWarning = range.Warning,
            DietRevenue = snapshot.DietRevenue,
            DietPaidCount = snapshot.DietPaidCount,
            ShopRevenue = snapshot.ShopRevenue,
            ShopPaidCount = snapshot.ShopPaidCount,
            TotalPaidRevenue = snapshot.DietRevenue + snapshot.ShopRevenue,
            TotalPaidCount = snapshot.DietPaidCount + snapshot.ShopPaidCount,
            AveragePaidAmount = snapshot.DietPaidCount + snapshot.ShopPaidCount == 0
                ? 0m
                : (snapshot.DietRevenue + snapshot.ShopRevenue) / (snapshot.DietPaidCount + snapshot.ShopPaidCount),
            ShopProductRevenue = snapshot.ShopProductRevenue,
            ShopShippingCollected = snapshot.ShopShippingCollected,
            ShopDiscountEstimate = snapshot.ShopDiscountEstimate,
            PendingDietAmount = snapshot.PendingDietAmount,
            PendingDietCount = snapshot.PendingDietCount,
            PendingShopAmount = snapshot.PendingShopAmount,
            PendingShopCount = snapshot.PendingShopCount,
            CancelledShopCount = snapshot.CancelledShopCount,
            CancelledShopAmount = snapshot.CancelledShopAmount,
            RecentTransactions = snapshot.RecentTransactions,
            DietFormCount = snapshot.DietFormCount,
            DietWaitingPaymentCount = snapshot.DietWaitingPaymentCount,
            DietWaitingDeliveryCount = snapshot.DietWaitingDeliveryCount,
            DietSentCount = snapshot.DietSentCount,
            CurrentDietDeliveryQueueCount = snapshot.CurrentDietDeliveryQueueCount,
            SelfDietCount = snapshot.SelfDietCount,
            OtherProfileDietCount = snapshot.OtherProfileDietCount,
            LegacyProfileDietCount = snapshot.LegacyProfileDietCount,
            CurrentUnpaidDietCount = snapshot.CurrentUnpaidDietCount,
            UnpaidOlderThanTwoDaysCount = snapshot.UnpaidOlderThanTwoDaysCount,
            OldestUnpaidDiets = snapshot.OldestUnpaidDiets,
            DeliveryQueue = snapshot.DeliveryQueue,
            DietRecipientCounts = snapshot.DietRecipientCounts,
            TopDietRecipients = snapshot.TopDietRecipients
        };
    }

    public Task<AdminReportsViewModel> GetFinancialAsync(string? from, string? to) => GetAsync(from, to);

    public async Task<AdminReportsChartViewModel> GetChartAsync(string? from, string? to)
    {
        var range = ResolveRange(from, to);
        if ((range.To - range.From).Days > 365)
            range = (range.To.AddDays(-365), range.To, "نمودارها حداکثر بازه‌ی یک‌ساله را نمایش می‌دهند.");
        var data = await _reports.GetChartDataAsync(range.From, range.To.AddDays(1));
        var days = Enumerable.Range(0, (range.To - range.From).Days + 1)
            .Select(offset => range.From.AddDays(offset).Date)
            .ToList();
        var dietRevenue = data.DietRevenue.ToDictionary(point => point.Date.Date, point => point.Amount);
        var shopRevenue = data.ShopRevenue.ToDictionary(point => point.Date.Date, point => point.Amount);
        var requests = data.Requests.ToDictionary(point => point.Date.Date);

        var calendar = new System.Globalization.PersianCalendar();
        string ToJalaliLabel(DateTime date)
        {
            var label = $"{calendar.GetYear(date):0000}/{calendar.GetMonth(date):00}/{calendar.GetDayOfMonth(date):00}";
            return ToPersianDigits(label);
        }

        return new AdminReportsChartViewModel
        {
            From = range.From,
            To = range.To,
            DateRangeWarning = range.Warning,
            Labels = days.Select(ToJalaliLabel).ToList(),
            DietRevenue = days.Select(day => dietRevenue.GetValueOrDefault(day)).ToList(),
            ShopRevenue = days.Select(day => shopRevenue.GetValueOrDefault(day)).ToList(),
            NewRequests = days.Select(day => requests.TryGetValue(day, out var point) ? point.Count : 0).ToList(),
            WaitingPayment = days.Select(day => requests.TryGetValue(day, out var point) ? point.WaitingPayment : 0).ToList(),
            WaitingDelivery = days.Select(day => requests.TryGetValue(day, out var point) ? point.WaitingDelivery : 0).ToList(),
            SentRequests = days.Select(day => requests.TryGetValue(day, out var point) ? point.Sent : 0).ToList()
        };
    }

    public async Task<AdminStagesReportViewModel> GetStagesAsync()
    {
        var people = await _reports.GetStagePeopleSummaryAsync();
        var stages = await _reports.GetSnapshotAsync(null, null, DateTime.Now);
        return new AdminStagesReportViewModel
        {
            TotalRecipients = people.TotalRecipients,
            RecipientsWithSentDiet = people.RecipientsWithSentDiet,
            RecipientsWithoutSentDiet = people.RecipientsWithoutSentDiet,
            MenRecipients = people.MenRecipients,
            WomenRecipients = people.WomenRecipients,
            UnknownGenderRecipients = people.UnknownGenderRecipients,
            MarriedAnswers = people.MarriedAnswers,
            SingleAnswers = people.SingleAnswers,
            OtherMaritalAnswers = people.OtherMaritalAnswers,
            TotalForms = stages.DietFormCount,
            WaitingPayment = stages.DietWaitingPaymentCount,
            WaitingDelivery = stages.DietWaitingDeliveryCount,
            SentForms = stages.DietSentCount,
            CurrentUnpaidCount = stages.CurrentUnpaidDietCount,
            UnpaidOlderThanTwoDaysCount = stages.UnpaidOlderThanTwoDaysCount,
            CurrentDeliveryQueueCount = stages.CurrentDietDeliveryQueueCount,
            OldestUnpaidDiets = stages.OldestUnpaidDiets,
            DeliveryQueue = stages.DeliveryQueue
        };
    }

    public Task<RecipientAnalytics> GetRecipientAnalyticsAsync(StageFilter filter)
    {
        DateTime? from = TryParsePersianDate(filter.From, out var start) ? start : null;
        DateTime? to = TryParsePersianDate(filter.To, out var end) && end < DateTime.MaxValue.Date ? end.AddDays(1) : null;
        return _reports.GetRecipientAnalyticsAsync(filter, from, to);
    }

    private static (DateTime From, DateTime To, string? Warning) ResolveRange(string? from, string? to)
    {
        var parsedFrom = TryParsePersianDate(from, out var fromDate);
        var parsedTo = TryParsePersianDate(to, out var toDate);
        var warning = (!string.IsNullOrWhiteSpace(from) && !parsedFrom) || (!string.IsNullOrWhiteSpace(to) && !parsedTo)
            ? "یکی از تاریخ‌ها قابل‌خواندن نبود و با تاریخ پیش‌فرض جایگزین شد."
            : null;

        var start = parsedFrom ? fromDate : DateTime.Today.AddDays(-29);
        var end = parsedTo ? toDate : DateTime.Today;
        if (start > end)
            (start, end) = (end, start);
        return (start.Date, end.Date, warning);
    }

    private static bool TryParsePersianDate(string? value, out DateTime date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = new string(value.Trim().Select(character =>
        {
            var digit = char.GetNumericValue(character);
            return digit is >= 0 and <= 9 && digit == Math.Truncate(digit)
                ? (char)('0' + (int)digit)
                : character;
        }).ToArray());
        var parts = normalized.Split(new[] { '/', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year)
            || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day))
            return false;

        try
        {
            date = new System.Globalization.PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0).Date;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static string ToPersianDigits(string value)
    {
        var digits = "۰۱۲۳۴۵۶۷۸۹";
        return new string(value.Select(character => char.IsAsciiDigit(character) ? digits[character - '0'] : character).ToArray());
    }
}

public sealed class AdminReportsSnapshot
{
    public decimal DietRevenue { get; init; }
    public int DietPaidCount { get; init; }
    public decimal ShopRevenue { get; init; }
    public int ShopPaidCount { get; init; }
    public decimal ShopProductRevenue { get; init; }
    public decimal ShopShippingCollected { get; init; }
    public decimal ShopDiscountEstimate { get; init; }
    public decimal PendingDietAmount { get; init; }
    public int PendingDietCount { get; init; }
    public decimal PendingShopAmount { get; init; }
    public int PendingShopCount { get; init; }
    public int CancelledShopCount { get; init; }
    public decimal CancelledShopAmount { get; init; }
    public IReadOnlyList<AdminFinancialTransaction> RecentTransactions { get; init; } = [];
    public int DietFormCount { get; init; }
    public int DietWaitingPaymentCount { get; init; }
    public int DietWaitingDeliveryCount { get; init; }
    public int DietSentCount { get; init; }
    public int CurrentDietDeliveryQueueCount { get; init; }
    public int SelfDietCount { get; init; }
    public int OtherProfileDietCount { get; init; }
    public int LegacyProfileDietCount { get; init; }
    public int CurrentUnpaidDietCount { get; init; }
    public int UnpaidOlderThanTwoDaysCount { get; init; }
    public IReadOnlyList<AdminReportDietRow> OldestUnpaidDiets { get; init; } = [];
    public IReadOnlyList<AdminReportDietRow> DeliveryQueue { get; init; } = [];
    public IReadOnlyList<AdminReportDietCountRow> DietRecipientCounts { get; init; } = [];
    public IReadOnlyList<AdminReportTopDietRecipientRow> TopDietRecipients { get; init; } = [];
}

public sealed class AdminFinancialTransaction
{
    public DateTime PaidAt { get; init; }
    public bool IsDiet { get; init; }
    public int Id { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? PaymentReference { get; init; }
    public decimal Amount { get; init; }
}

public sealed class AdminStagePeopleSummary
{
    public int TotalRecipients { get; init; }
    public int RecipientsWithSentDiet { get; init; }
    public int RecipientsWithoutSentDiet { get; init; }
    public int MenRecipients { get; init; }
    public int WomenRecipients { get; init; }
    public int UnknownGenderRecipients { get; init; }
    public int MarriedAnswers { get; init; }
    public int SingleAnswers { get; init; }
    public int OtherMaritalAnswers { get; init; }
}

public sealed class AdminReportDietCountRow
{
    public string DietName { get; init; } = string.Empty;
    public int RecipientCount { get; init; }
}

public sealed class AdminReportTopDietRecipientRow
{
    public string RecipientName { get; init; } = string.Empty;
    public int DietCount { get; init; }
}

public sealed class AdminReportDietRow
{
    public int Id { get; init; }
    public string OwnerName { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string DietName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public decimal Amount { get; init; }
}

public sealed class AdminReportsChartData
{
    public IReadOnlyList<AdminReportDailyAmount> DietRevenue { get; init; } = [];
    public IReadOnlyList<AdminReportDailyAmount> ShopRevenue { get; init; } = [];
    public IReadOnlyList<AdminReportDailyRequestCount> Requests { get; init; } = [];
}

public sealed class AdminReportDailyAmount
{
    public DateTime Date { get; init; }
    public decimal Amount { get; init; }
}

public sealed class AdminReportDailyRequestCount
{
    public DateTime Date { get; init; }
    public int Count { get; init; }
    public int WaitingPayment { get; init; }
    public int WaitingDelivery { get; init; }
    public int Sent { get; init; }
}
