using Application.Legacy.Dto.ViewModel.User;
using Domain.User;

namespace Application.Users;

public interface IUserRepository
{
    Task<MyUser?> GetByUserNameAsync(string userName);
    Task<MyUser?> GetByEmailAsync(string email);
    Task<MyUser?> GetLoginUserAsync(string userName, string passwordHash);
    Task<MyUser?> GetByActiveCodeAsync(string code);
    Task<MyUser?> GetByIdWithRolesAsync(int userId);
    Task<IReadOnlyList<MyUser>> GetPageAsync(int page, int size);
    Task<IReadOnlyList<MyUser>> GetAdminsAsync(string excludedEmail);
    Task<IReadOnlyList<MyUser>> GetNonAdminsAsync();
    Task<MyUser> InsertAsync(MyUser user);
    Task<MyUser> UpdateAsync(MyUser user);
}
