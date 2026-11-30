using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Domain.User.Permission;
using Application.Legacy.Enums;

namespace Application.Admin
{
    public interface IRolePermissionService
    {
        Task<IEnumerable<RolePermission>> GetMenuOfRoleAsync(int RoleId);
        Task<IEnumerable<RolePermission>> GetPermissionOfRoleAsync(int RoleId);
        Task<IEnumerable<RolePermission>> getallAsync();
        Task<bool> BulkInsertAsync(List<RolePermission> list);

        Task<bool> BulkDeleteAsync(List<RolePermission> list);
        Task<bool> ReplaceForRoleAsync(int roleId, IReadOnlyCollection<int> permissionIds, MenuStatus status);
    }
}
