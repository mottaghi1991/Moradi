using Application.Users;
using Application.Legacy.Dto.ViewModel.User;
using Infrastructure.Persistence;
using Domain.User;
using Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Users;

public sealed class UserRepository : IUserRepository
{
    private readonly MyContext _context;
    public UserRepository(MyContext context) => _context = context;
    public Task<MyUser?> GetByUserNameAsync(string userName) => _context.MyUser.FirstOrDefaultAsync(x => x.UserName == userName);
    public Task<MyUser?> GetByEmailAsync(string email) => _context.MyUser.FirstOrDefaultAsync(x => x.Email == email);
    public Task<MyUser?> GetLoginUserAsync(string userName, string passwordHash) => _context.MyUser.FirstOrDefaultAsync(x => x.UserName == userName && x.PassWord == passwordHash && x.IsActive);
    public Task<MyUser?> GetByActiveCodeAsync(string code) => _context.MyUser.FirstOrDefaultAsync(x => x.ActiveCode == code);
    public Task<MyUser?> GetByIdWithRolesAsync(int id) => _context.MyUser.Include(x => x.UserRoles).ThenInclude(x => x.Role).ThenInclude(x => x.RolePermissions).ThenInclude(x => x.PermissionList).FirstOrDefaultAsync(x => x.ItUserId == id);
    public async Task<IReadOnlyList<MyUser>> GetPageAsync(int page, int size) => await _context.MyUser.AsNoTracking().Skip((page - 1) * size).Take(size).ToListAsync();
    public async Task<IReadOnlyList<MyUser>> GetAdminsAsync(string excludedEmail) => await _context.MyUser.AsNoTracking().Where(x => x.IsAdmin && x.Email != excludedEmail).ToListAsync();
    public async Task<IReadOnlyList<MyUser>> GetNonAdminsAsync() => await _context.MyUser.AsNoTracking().Where(x => !x.IsAdmin).ToListAsync();
    public async Task<MyUser> InsertAsync(MyUser user) { _context.MyUser.Add(user); await _context.SaveChangesAsync(); return user; }
    public async Task<MyUser> UpdateAsync(MyUser user) { _context.MyUser.Update(user); await _context.SaveChangesAsync(); return user; }
}
