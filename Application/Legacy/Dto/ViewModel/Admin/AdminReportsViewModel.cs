namespace Application.Legacy.Dto.ViewModel.Admin;

public sealed class AdminReportsViewModel
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? DateRangeWarning { get; set; }
    public decimal DietRevenue { get; set; }
    public int DietPaidCount { get; set; }
    public decimal ShopRevenue { get; set; }
    public int ShopPaidCount { get; set; }
    public decimal TotalPaidRevenue { get; set; }
    public int TotalPaidCount { get; set; }
    public decimal AveragePaidAmount { get; set; }
    public decimal ShopProductRevenue { get; set; }
    public decimal ShopShippingCollected { get; set; }
    public decimal ShopDiscountEstimate { get; set; }
    public decimal PendingDietAmount { get; set; }
    public int PendingDietCount { get; set; }
    public decimal PendingShopAmount { get; set; }
    public int PendingShopCount { get; set; }
    public int CancelledShopCount { get; set; }
    public decimal CancelledShopAmount { get; set; }
    public IReadOnlyList<Application.Admin.Reports.AdminFinancialTransaction> RecentTransactions { get; set; } = [];
    public int DietFormCount { get; set; }
    public int DietWaitingPaymentCount { get; set; }
    public int DietWaitingDeliveryCount { get; set; }
    public int DietSentCount { get; set; }
    public int CurrentDietDeliveryQueueCount { get; set; }
    public int SelfDietCount { get; set; }
    public int OtherProfileDietCount { get; set; }
    public int LegacyProfileDietCount { get; set; }
    public int CurrentUnpaidDietCount { get; set; }
    public int UnpaidOlderThanTwoDaysCount { get; set; }
    public IReadOnlyList<Application.Admin.Reports.AdminReportDietRow> OldestUnpaidDiets { get; set; } = [];
    public IReadOnlyList<Application.Admin.Reports.AdminReportDietRow> DeliveryQueue { get; set; } = [];
    public IReadOnlyList<Application.Admin.Reports.AdminReportDietCountRow> DietRecipientCounts { get; set; } = [];
    public IReadOnlyList<Application.Admin.Reports.AdminReportTopDietRecipientRow> TopDietRecipients { get; set; } = [];
}

public sealed class AdminReportsChartViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? DateRangeWarning { get; set; }
    public IReadOnlyList<string> Labels { get; set; } = [];
    public IReadOnlyList<decimal> DietRevenue { get; set; } = [];
    public IReadOnlyList<decimal> ShopRevenue { get; set; } = [];
    public IReadOnlyList<int> NewRequests { get; set; } = [];
    public IReadOnlyList<int> WaitingPayment { get; set; } = [];
    public IReadOnlyList<int> WaitingDelivery { get; set; } = [];
    public IReadOnlyList<int> SentRequests { get; set; } = [];
}
