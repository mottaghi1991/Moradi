using Domain.User.Permission;
using Application.Legacy.Enums;

namespace Application.Admin;

public interface IRolePermissionRepository
{
    Task<IReadOnlyList<RolePermission>> GetMenuAsync(int roleId);
    Task<IReadOnlyList<RolePermission>> GetPermissionsAsync(int roleId);
    Task<IReadOnlyList<RolePermission>> GetAllAsync();
    Task<bool> InsertManyAsync(IReadOnlyCollection<RolePermission> items);
    Task<bool> DeleteManyAsync(IReadOnlyCollection<RolePermission> items);
    Task<bool> ReplaceAsync(int roleId, IReadOnlyCollection<int> permissionIds, MenuStatus status);
}
