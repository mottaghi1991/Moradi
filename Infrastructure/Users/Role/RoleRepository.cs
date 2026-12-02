using Application.Admin;
using Infrastructure.Persistence;
using Domain.User;
using Domain.User.Permission;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Users;

public sealed class RoleRepository : IRoleRepository
{
    private readonly MyContext _context;
    public RoleRepository(MyContext context) => _context = context;
    public async Task<IReadOnlyList<Role>> GetAllAsync() => await _context.Role.AsNoTracking().ToListAsync();
    public Task<Role?> GetByIdAsync(int id) => _context.Role.FirstOrDefaultAsync(x => x.RoleId == id);
    public async Task<Role> InsertAsync(Role role) { _context.Role.Add(role); await _context.SaveChangesAsync(); return role; }
    public async Task<Role> UpdateAsync(Role role) { _context.Role.Update(role); await _context.SaveChangesAsync(); return role; }
    public async Task<bool> DeleteAsync(Role role) { _context.Role.Remove(role); return await _context.SaveChangesAsync() > 0; }
    public async Task<IReadOnlyList<UserRole>> GetUsersAsync(int roleId) => await _context.Set<UserRole>().Where(x => x.RoleId == roleId).ToListAsync();
    public async Task<IReadOnlyList<UserRole>> GetUserRolesAsync() => await _context.Set<UserRole>().ToListAsync();
    public async Task<bool> InsertUserRoleAsync(UserRole role) { _context.Set<UserRole>().Add(role); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> InsertUserRolesAsync(IEnumerable<UserRole> roles) { _context.Set<UserRole>().AddRange(roles); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> DeleteUserRolesAsync(IEnumerable<UserRole> roles) { _context.Set<UserRole>().RemoveRange(roles); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> ReplaceUsersForRoleAsync(int roleId, IReadOnlyCollection<UserRole> replacement)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            await _context.Set<UserRole>().Where(item => item.RoleId == roleId).ExecuteDeleteAsync();
            if (replacement.Count > 0)
                await _context.Set<UserRole>().AddRangeAsync(replacement);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            return false;
        }
    }
}
