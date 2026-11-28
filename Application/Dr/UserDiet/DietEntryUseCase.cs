using Domain.Dr;
using Domain;

namespace Application.Dr;

public sealed class DietEntryUseCase : IDietEntryUseCase
{
    private readonly IUserDiet _userDiet;

    public DietEntryUseCase(IUserDiet userDiet) => _userDiet = userDiet;

    public async Task<DietEntryDecision> ResolveAsync(
        int userId,
        int dietId,
        int? profileId,
        string? profileName,
        int parentId,
        int? approvedExpiredOrderId)
    {
        var orders = parentId == 0
            ? (await _userDiet.GetAllDietsByUserIdAndDietId(userId, dietId, profileId, profileName)).ToList()
            : new List<UserDiet>();
        var cutoff = DateTime.UtcNow.AddHours(-48);

        var approvedExpiredOrder = approvedExpiredOrderId.HasValue
            ? await _userDiet.GetUserDietById(approvedExpiredOrderId.Value)
            : null;
        var hasApprovedExpiredOrder = approvedExpiredOrder != null
            && approvedExpiredOrder.UserId == userId
            && approvedExpiredOrder.DietId == dietId
            && approvedExpiredOrder.ParentId == parentId
            && approvedExpiredOrder.ProfileId == profileId
            && approvedExpiredOrder.Status == UserDietstatus.FillForm
            && approvedExpiredOrder.CreateAt <= cutoff
            && (parentId != 0 || orders.Any(order => order.Id == approvedExpiredOrder.Id));

        if (parentId != 0)
            return new(DietEntryAction.ContinueForm, ApprovedExpiredOrderId: hasApprovedExpiredOrder
                ? approvedExpiredOrder!.Id
                : null);

        var latestUnpaid = orders
            .Where(order => order.Status == UserDietstatus.FillForm)
            .OrderByDescending(order => order.CreateAt)
            .FirstOrDefault();
        var hasRecentUnpaid = latestUnpaid != null && latestUnpaid.CreateAt > cutoff;
        var hasExpiredUnpaid = orders.Any(order =>
            order.Status == UserDietstatus.FillForm && order.CreateAt <= cutoff);
        var hasPaidAwaitingDelivery = orders.Any(order => order.Status == UserDietstatus.Pay);

        if (hasRecentUnpaid || hasPaidAwaitingDelivery || (hasExpiredUnpaid && !hasApprovedExpiredOrder))
            return new(DietEntryAction.ShowLastDiet);

        var previousDiet = orders
            .Where(order => order.Status == UserDietstatus.send)
            .OrderByDescending(order => order.CreateAt)
            .FirstOrDefault();
        if (previousDiet != null)
            return new(DietEntryAction.StartFollowUp, previousDiet.Id);

        if (orders.Any(order => order.Status != UserDietstatus.FillForm || order.CreateAt > cutoff))
            return new(DietEntryAction.ShowLastDiet);

        var hasExistingDiet = await _userDiet.UserHasDiet(userId, dietId, profileId);
        return new(
            DietEntryAction.ContinueForm,
            ApprovedExpiredOrderId: hasApprovedExpiredOrder ? approvedExpiredOrder!.Id : null,
            HasExistingDiet: hasExistingDiet);
    }
}
