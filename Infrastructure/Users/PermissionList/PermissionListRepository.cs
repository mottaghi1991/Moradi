using Application.Admin;
using Infrastructure.Persistence;
using Domain.User.Permission;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure.Users;

public sealed class PermissionListRepository : IPermissionListRepository
{
    private readonly MyContext _context;
    public PermissionListRepository(MyContext context) => _context = context;
    public Task<List<PermissionList>> GetAllAsync(Expression<Func<PermissionList, bool>>? predicate = null)
    {
        IQueryable<PermissionList> query = _context.PermissionList;
        if (predicate is not null) query = query.Where(predicate);
        return query.ToListAsync();
    }
    public async Task<PermissionList> InsertAsync(PermissionList permission) { _context.PermissionList.Add(permission); await _context.SaveChangesAsync(); return permission; }
    public Task<PermissionList?> GetByIdAsync(int id) => _context.PermissionList.FirstOrDefaultAsync(x => x.Id == id);
    public Task<bool> HasAnyAsync() => _context.PermissionList.AnyAsync();
    public async Task<PermissionList> UpdateAsync(PermissionList permission) { _context.PermissionList.Update(permission); await _context.SaveChangesAsync(); return permission; }
    public async Task<bool> DeleteAsync(PermissionList permission) { _context.PermissionList.Remove(permission); return await _context.SaveChangesAsync() > 0; }
}
