using Application.Legacy.Dto.ViewModel.main;

namespace Application.Files;

public interface IFileStorage
{
    string GetFileName(IUploadedFile file);
    FileUploadResult UploadFile(IUploadedFile file, string fileName, string folderName);
    FileUploadResult DeleteFile(string path);
    void CheckSize(IUploadedFile file, int maxSizeMb);
}
