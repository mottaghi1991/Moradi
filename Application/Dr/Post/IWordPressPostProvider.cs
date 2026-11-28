using Application.Legacy.Dto.ViewModel.WP;

namespace Application.Dr;

public interface IWordPressPostProvider
{
    Task<List<WordPressPost>> GetTopAsync(int count);
}
