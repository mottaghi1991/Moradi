namespace Application.Admin.Reports;

public sealed class AdminReportsService : IAdminReportsService
{
    private readonly IAdminReportsRepository _repository;

    public AdminReportsService(IAdminReportsRepository repository) => _repository = repository;

    public Task<AdminReportsSnapshot> GetSnapshotAsync(DateTime? fromInclusive, DateTime? toExclusive, DateTime now)
        => _repository.GetSnapshotAsync(fromInclusive, toExclusive, now);

    public Task<AdminReportsChartData> GetChartDataAsync(DateTime fromInclusive, DateTime toExclusive)
        => _repository.GetChartDataAsync(fromInclusive, toExclusive);

    public Task<AdminStagePeopleSummary> GetStagePeopleSummaryAsync()
        => _repository.GetStagePeopleSummaryAsync();
}
