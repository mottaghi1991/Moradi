using Application.Admin.Reports;

namespace Application.Legacy.Dto.ViewModel.Admin;

public sealed class AdminStagesReportViewModel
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
    public int TotalForms { get; init; }
    public int WaitingPayment { get; init; }
    public int WaitingDelivery { get; init; }
    public int SentForms { get; init; }
    public int CurrentUnpaidCount { get; init; }
    public int UnpaidOlderThanTwoDaysCount { get; init; }
    public int CurrentDeliveryQueueCount { get; init; }
    public IReadOnlyList<AdminReportDietRow> OldestUnpaidDiets { get; init; } = [];
    public IReadOnlyList<AdminReportDietRow> DeliveryQueue { get; init; } = [];
}
