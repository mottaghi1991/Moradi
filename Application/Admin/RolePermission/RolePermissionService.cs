using Domain.User.Permission;
using Application.Legacy.Enums;

namespace Application.Admin;

public sealed class RolePermissionService : IRolePermissionService
{
    private readonly IRolePermissionRepository _repository;
    public RolePermissionService(IRolePermissionRepository repository) => _repository = repository;
    public async Task<IEnumerable<RolePermission>> GetMenuOfRoleAsync(int RoleId) => await _repository.GetMenuAsync(RoleId);
    public async Task<IEnumerable<RolePermission>> GetPermissionOfRoleAsync(int RoleId) => await _repository.GetPermissionsAsync(RoleId);
    public async Task<IEnumerable<RolePermission>> getallAsync() => await _repository.GetAllAsync();
    public Task<bool> BulkInsertAsync(List<RolePermission> list) => _repository.InsertManyAsync(list);
    public Task<bool> BulkDeleteAsync(List<RolePermission> list) => _repository.DeleteManyAsync(list);
    public Task<bool> ReplaceForRoleAsync(int roleId, IReadOnlyCollection<int> permissionIds, MenuStatus status) =>
        _repository.ReplaceAsync(roleId, permissionIds, status);
}
