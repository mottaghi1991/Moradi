using Application.Dr;
using Infrastructure.Persistence;
using Domain.Dr;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Dr;

public sealed class FileListRepository : IFileListRepository
{
    private readonly MyContext _context;

    public FileListRepository(MyContext context)
    {
        _context = context;
    }

    public async Task<bool> AddAsync(FileList fileList)
    {
        await _context.Set<FileList>().AddAsync(fileList);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteByPathAsync(string path)
    {
        var fileList = await _context.Set<FileList>()
            .FirstOrDefaultAsync(item => item.File == path);

        if (fileList == null)
            return false;

        _context.Set<FileList>().Remove(fileList);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<FileList>> GetByUserDietAsync(int userDietId, bool userFile)
    {
        return await _context.Set<FileList>()
            .AsNoTracking()
            .Where(item => item.UserDietId == userDietId && item.UserFile == userFile)
            .ToListAsync();
    }
}
