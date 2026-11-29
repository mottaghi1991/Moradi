using Application.Legacy.Dto.ViewModel.main;
using Microsoft.AspNetCore.Http;

namespace Application.Files;

public interface IFileStorage
{
    string GetFileName(IFormFile file);
    FileUploadResult UploadFile(IFormFile file, string fileName, string folderName);
    FileUploadResult DeleteFile(string path);
    void CheckSize(IFormFile file, int maxSizeMb);
}
