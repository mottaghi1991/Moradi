using Application.Legacy.Dto.ViewModel.Dr;

namespace Application.Dr;

public interface IDietFormQuery
{
    Task<ShowQuestionToUserVM> BuildAsync(int userId, int dietId, string dietName, int parentId,
        int? profileId, string? profileName, string? profileRelationship, int? previousAnswersOrderId = null);
    Task<string?> GetLegacyRecipientNameAsync(int userId, int userDietId);
}
