using Application.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class PostRepository : IPostRepository
{
    private readonly MyContext _context;
    public PostRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Post>> GetPageAsync(int page, int pageSize) => await _context.posts.AsNoTracking()
        .OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    public Task<Post?> GetByIdAsync(int id) => _context.posts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    public async Task<IReadOnlyList<Post>> GetTopAsync(int count) => await _context.posts.AsNoTracking().OrderByDescending(x => x.Id).Take(count).ToListAsync();
    public Task<int> CountAsync() => _context.posts.CountAsync();
}
