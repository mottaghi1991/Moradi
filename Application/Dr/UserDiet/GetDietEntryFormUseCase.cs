namespace Application.Dr;

public sealed class GetDietEntryFormUseCase : IGetDietEntryFormUseCase
{
    private readonly IDietEntryUseCase _entry;
    private readonly IDietFormQuery _form;

    public GetDietEntryFormUseCase(IDietEntryUseCase entry, IDietFormQuery form)
    {
        _entry = entry;
        _form = form;
    }

    public async Task<DietEntryFormResult> ExecuteAsync(int userId, int dietId, string dietName, int parentId,
        int? profileId, string? profileName, string? profileRelationship, int? approvedExpiredOrderId)
    {
        var decision = await _entry.ResolveAsync(userId, dietId, profileId, profileName, parentId, approvedExpiredOrderId);
        if (decision.Action != DietEntryAction.ContinueForm)
            return new(decision, null);

        var form = await _form.BuildAsync(userId, dietId, dietName, parentId, profileId, profileName,
            profileRelationship, decision.ApprovedExpiredOrderId);
        return new(decision, form);
    }
}
