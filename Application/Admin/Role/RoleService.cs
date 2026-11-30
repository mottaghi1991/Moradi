using Domain.User;
using Domain.User.Permission;

namespace Application.Admin;

public sealed class RoleService : IRoleService
{
    private readonly IRoleRepository _repository;
    public RoleService(IRoleRepository repository) => _repository = repository;
    public async Task<IEnumerable<Role>> GetAllRoleAsync() => await _repository.GetAllAsync();
    public Task<Role?> GetRoleAsync(int RoleId) => _repository.GetByIdAsync(RoleId);
    public Task<Role> insertAsync(Role role) => _repository.InsertAsync(role);
    public Task<Role> updateAsync(Role role) => _repository.UpdateAsync(role);
    public Task<bool> deleteAsync(Role role) => _repository.DeleteAsync(role);
    public async Task<IEnumerable<UserRole>> GetAllUSerOfRoleAsync(int RoleId) => await _repository.GetUsersAsync(RoleId);
    public Task<bool> BulkDeleteAsync(IEnumerable<UserRole> List) => _repository.DeleteUserRolesAsync(List);
    public Task<bool> BulkInsertAsync(IEnumerable<UserRole> List) => _repository.InsertUserRolesAsync(List);
    public async Task<IEnumerable<UserRole>> GetAllUserRoleAsync() => await _repository.GetUserRolesAsync();
    public Task<bool> UserRoleInsertAsync(UserRole userRole) => _repository.InsertUserRoleAsync(userRole);
    public Task<bool> ReplaceUsersForRoleAsync(int roleId, IEnumerable<int> userIds)
    {
        var replacement = userIds.Distinct().Select(userId => new UserRole { RoleId = roleId, UserId = userId }).ToArray();
        return _repository.ReplaceUsersForRoleAsync(roleId, replacement);
    }
}
