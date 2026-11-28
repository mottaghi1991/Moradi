using Domain.Dr;

namespace Application.Dr;

public sealed class FileListService : IFileListService
{
    private readonly IFileListRepository _repository;

    public FileListService(IFileListRepository repository)
    {
        _repository = repository;
    }

    public Task<bool> AddAsync(FileList fileList) => _repository.AddAsync(fileList);

    public Task<bool> DeleteByPathAsync(string path) => _repository.DeleteByPathAsync(path);

    public Task<IReadOnlyList<FileList>> GetByUserDietAsync(int userDietId, bool userFile) =>
        _repository.GetByUserDietAsync(userDietId, userFile);
}
