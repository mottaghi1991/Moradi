using Application.Legacy.Dto.ViewModel.WP;
using Domain.Dr;

namespace Application.Dr;

public sealed class PostService : IPostService
{
    private readonly IPostRepository _repository;
    private readonly IWordPressPostProvider _wordpress;
    public PostService(IPostRepository repository, IWordPressPostProvider wordpress) { _repository = repository; _wordpress = wordpress; }
    public async Task<IEnumerable<Post>> GetAllPostPaging(int pageid, int number) => await _repository.GetPageAsync(pageid, number);
    public Task<Post?> GetpostById(int id) => _repository.GetByIdAsync(id);
    public async Task<IEnumerable<Post>> GetTopPost(int number) => await _repository.GetTopAsync(number);
    public Task<int> PostCount() => _repository.CountAsync();
    public Task<List<WordPressPost>> GetTopWordPressPost(int count) => _wordpress.GetTopAsync(count);
}
