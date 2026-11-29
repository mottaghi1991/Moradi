using Domain.User;
using Domain.User.Permission;

namespace Application.Admin;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> GetAllAsync(); Task<Role?> GetByIdAsync(int id); Task<Role> InsertAsync(Role role);
    Task<Role> UpdateAsync(Role role); Task<bool> DeleteAsync(Role role); Task<IReadOnlyList<UserRole>> GetUsersAsync(int roleId);
    Task<IReadOnlyList<UserRole>> GetUserRolesAsync(); Task<bool> InsertUserRoleAsync(UserRole role);
    Task<bool> InsertUserRolesAsync(IEnumerable<UserRole> roles); Task<bool> DeleteUserRolesAsync(IEnumerable<UserRole> roles);
    Task<bool> ReplaceUsersForRoleAsync(int roleId, IReadOnlyCollection<UserRole> replacement);
}
