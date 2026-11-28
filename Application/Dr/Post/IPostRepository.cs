using Domain.Dr;

namespace Application.Dr;

public interface IPostRepository
{
    Task<IReadOnlyList<Post>> GetPageAsync(int page, int pageSize);
    Task<Post?> GetByIdAsync(int id);
    Task<IReadOnlyList<Post>> GetTopAsync(int count);
    Task<int> CountAsync();
}
