namespace Application.Admin.Reports;

public sealed record StageFilter(string? From, string? To, int? Gender, int? DietId);

public sealed record StageMetric(string Label, string Value, int Sample);

public sealed record StageBar(string Label, int Count);

public sealed record StageDistribution(string Title, int Sample, IReadOnlyList<StageBar> Bars);

public sealed record StageDietOption(int Id, string Name);

public sealed class RecipientAnalytics
{
    public StageFilter Filter { get; init; } = new(null, null, null, null);
    public IReadOnlyList<StageDietOption> Diets { get; init; } = [];
    public IReadOnlyList<StageMetric> Metrics { get; init; } = [];
    public IReadOnlyList<StageDistribution> Distributions { get; init; } = [];
    public int TotalForms { get; init; }
    public int WaitingPayment { get; init; }
    public int WaitingDelivery { get; init; }
    public int SentForms { get; init; }
    public int TotalRecipients { get; init; }
    public int SentRecipients { get; init; }
    public int Men { get; init; }
    public int Women { get; init; }
    public string? Warning { get; init; }
}
