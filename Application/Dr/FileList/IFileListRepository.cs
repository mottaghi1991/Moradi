using Domain.Dr;

namespace Application.Dr;

public interface IFileListRepository
{
    Task<bool> AddAsync(FileList fileList);
    Task<bool> DeleteByPathAsync(string path);
    Task<IReadOnlyList<FileList>> GetByUserDietAsync(int userDietId, bool userFile);
}
