using Domain.User.Permission;
using System.Linq.Expressions;

namespace Application.Admin;

public interface IPermissionListRepository
{
    Task<List<PermissionList>> GetAllAsync(Expression<Func<PermissionList, bool>>? predicate = null);
    Task<PermissionList> InsertAsync(PermissionList permission);
    Task<PermissionList?> GetByIdAsync(int id);
    Task<PermissionList> UpdateAsync(PermissionList permission);
    Task<bool> DeleteAsync(PermissionList permission);
    Task<bool> HasAnyAsync();
}
