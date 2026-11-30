namespace Application.Admin.Reports;

public interface IAdminReportsService
{
    Task<AdminReportsSnapshot> GetSnapshotAsync(DateTime? fromInclusive, DateTime? toExclusive, DateTime now);
    Task<AdminReportsChartData> GetChartDataAsync(DateTime fromInclusive, DateTime toExclusive);
    Task<AdminStagePeopleSummary> GetStagePeopleSummaryAsync();
}
