using Application.Admin;
using Application.Legacy.Dto.ViewModel.main;

namespace Application.MainPage;

public sealed class GetContactPageQuery : IGetContactPageQuery
{
    private readonly IGetSiteSettingsUseCase _settings;
    private readonly IComment _comments;

    public GetContactPageQuery(IGetSiteSettingsUseCase settings, IComment comments)
    {
        _settings = settings;
        _comments = comments;
    }

    public async Task<ShowContactUsVM> ExecuteAsync() => new()
    {
        Setting = await _settings.ExecuteAsync(),
        comments = await _comments.GetHomeComment()
    };
}
