using Application.Legacy.Dto.ViewModel.Dr.DietVM;
using Application.Legacy.Dto.ViewModel.Dr;
using Application.Legacy.Dto.ViewModel.Dr.QuestionFolder;
using Domain.Dr;
using Domain;
using Application.Legacy.Extensions;

namespace Application.Dr;

public sealed class SubmitDietAnswersUseCase : ISubmitDietAnswersUseCase
{
    private readonly IUserDiet _userDiet;
    private readonly IDietProfileService _profileService;

    public SubmitDietAnswersUseCase(IUserDiet userDiet, IDietProfileService profileService)
    {
        _userDiet = userDiet;
        _profileService = profileService;
    }

    public async Task<SubmitDietAnswersPreparation> PrepareAsync(ShowQuestionToUserVM form, int userId)
    {
        var parentId = form.parentId.GetValueOrDefault();
        if (parentId != 0)
        {
            var parent = await _userDiet.GetUserDietById(parentId);
            if (parent == null || parent.UserId != userId || parent.DietId != form.DietId
                || parent.Status != UserDietstatus.send)
                return new(SubmitDietAnswersOutcome.ParentOrderNotFoundOrNotAllowed);

            form.ProfileId = parent.ProfileId;
            return new(SubmitDietAnswersOutcome.Prepared);
        }
        else
        {
            if (!form.ProfileId.HasValue)
                return new(SubmitDietAnswersOutcome.ProfileNotFoundOrNotOwned);

            var profile = await _profileService.GetProfileAsync(userId, form.ProfileId.Value);
            if (profile == null)
                return new(SubmitDietAnswersOutcome.ProfileNotFoundOrNotOwned);

            return new(SubmitDietAnswersOutcome.Prepared, profile.FullName);
        }
    }

    public DietAnswerUploadValidation ValidateUploads(ShowQuestionToUserVM form)
    {
        var files = form.Questions?
            .Where(question => question.Attachments != null)
            .SelectMany(question => question.Attachments!)
            .ToList() ?? new List<Microsoft.AspNetCore.Http.IFormFile>();

        if (FileTools.GetAllSize(files) / 1024 / 1024 > 2)
            return DietAnswerUploadValidation.TooLarge;
        return FileTools.IsValidUploadedFile(files)
            ? DietAnswerUploadValidation.Valid
            : DietAnswerUploadValidation.InvalidFile;
    }

    public async Task<SubmitDietAnswersResult> ExecuteAsync(ShowQuestionToUserVM form, int userId, string? recipientName)
    {
        if (form.parentId.GetValueOrDefault() == 0)
        {
            form.Questions.Insert(0, new DynamicQuestionVm
            {
                DietId = form.DietId,
                Answer = recipientName ?? string.Empty,
                QuestionId = 1,
                IsRequired = true
            });
        }

        var result = await _userDiet.InsertAnswerAsync(form, userId);
        if (result.UserDiet == null)
            return new(SubmitDietAnswersOutcome.Failed);

        return new(SubmitDietAnswersOutcome.Saved, result.UserDiet, result.IsDuplicate);
    }
}
