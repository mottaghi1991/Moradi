using Application.Admin;
using Application.Legacy.Enums;
using Infrastructure.Persistence;
using Domain.User.Permission;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Users;

public sealed class RolePermissionRepository : IRolePermissionRepository
{
    private readonly MyContext _context;
    private readonly ILogger<RolePermissionRepository> _logger;
    public RolePermissionRepository(MyContext context, ILogger<RolePermissionRepository> logger)
    {
        _context = context;
        _logger = logger;
    }
    public async Task<IReadOnlyList<RolePermission>> GetMenuAsync(int roleId) => await _context.RolePermission
        .AsNoTracking().Where(x => x.RoleId == roleId && x.PermissionList.Status == (int)MenuStatus.menu)
        .Include(x => x.Role).Include(x => x.PermissionList).ToListAsync();
    public async Task<IReadOnlyList<RolePermission>> GetPermissionsAsync(int roleId) => await _context.RolePermission
        .AsNoTracking().Include(x => x.PermissionList).Where(x => x.RoleId == roleId && x.PermissionList.Status == (int)MenuStatus.permission).ToListAsync();
    public async Task<IReadOnlyList<RolePermission>> GetAllAsync() => await _context.RolePermission.AsNoTracking().ToListAsync();
    public async Task<bool> InsertManyAsync(IReadOnlyCollection<RolePermission> items) { _context.RolePermission.AddRange(items); return await _context.SaveChangesAsync() > 0; }
    public async Task<bool> DeleteManyAsync(IReadOnlyCollection<RolePermission> items) { _context.RolePermission.RemoveRange(items); return await _context.SaveChangesAsync() > 0; }

    public async Task<bool> ReplaceAsync(int roleId, IReadOnlyCollection<int> permissionIds, MenuStatus status)
    {
        var ids = permissionIds.Where(id => id > 0).Distinct().ToArray();
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            if (!await _context.Role.AnyAsync(role => role.RoleId == roleId))
                return false;

            if (ids.Length > 0)
            {
                var validCount = await _context.PermissionList.CountAsync(permission =>
                    ids.Contains(permission.Id) && permission.Status == (int)status);
                if (validCount != ids.Length)
                    return false;
            }

            var currentItems = await _context.RolePermission
                .Where(item => item.RoleId == roleId && item.PermissionList.Status == (int)status)
                .ToListAsync();
            _context.RolePermission.RemoveRange(currentItems);
            await _context.SaveChangesAsync();

            if (ids.Length > 0)
            {
                _context.RolePermission.AddRange(ids.Select(id => new RolePermission
                {
                    RoleId = roleId,
                    PermissionListId = id
                }));
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (Exception exception)
        {
            try
            {
                await transaction.RollbackAsync();
            }
            catch (Exception rollbackException)
            {
                _logger.LogError(rollbackException, "Could not roll back role assignment update for role {RoleId}", roleId);
            }

            _logger.LogError(exception, "Could not replace {PermissionStatus} assignments for role {RoleId}", status, roleId);
            return false;
        }
    }
}
