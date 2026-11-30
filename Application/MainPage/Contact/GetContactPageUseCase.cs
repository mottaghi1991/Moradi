using Application.Admin;
using Application.Legacy.Dto.ViewModel.main;

namespace Application.MainPage;

public sealed class GetContactPageUseCase : IGetContactPageUseCase
{
    private readonly ISiteSettingsService _settings;
    private readonly ICommentService _comments;

    public GetContactPageUseCase(ISiteSettingsService settings, ICommentService comments)
    {
        _settings = settings;
        _comments = comments;
    }

    public async Task<ShowContactUsVM> ExecuteAsync() => new()
    {
        Setting = await _settings.GetAsync(),
        comments = await _comments.GetHomeComment()
    };
}
