namespace Application.Admin.Reports;

public interface IAdminReportsRepository
{
    Task<AdminReportsSnapshot> GetSnapshotAsync(DateTime? fromInclusive, DateTime? toExclusive, DateTime now);
    Task<AdminReportsChartData> GetChartDataAsync(DateTime fromInclusive, DateTime toExclusive);
    Task<AdminStagePeopleSummary> GetStagePeopleSummaryAsync();
    Task<RecipientAnalytics> GetRecipientAnalyticsAsync(StageFilter filter, DateTime? from, DateTime? to);
}
