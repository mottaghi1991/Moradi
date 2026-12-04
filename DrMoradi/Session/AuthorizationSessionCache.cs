using Application.Admin;
using Domain.User.Permission;

namespace DrMoradi.Session;

public static class AuthorizationSessionCache
{
    public const string UserPermissionsKey = "UserPermission";
    public const string UserPermissionsUserIdKey = "UserPermissionUserId";
    public const string SystemRoutesKey = "SystemRoutes";
    public const string SystemRoutesUserIdKey = "SystemRoutesUserId";
    public const string MenusKey = "menus";
    public const string MenusUserIdKey = "menusUserId";

    public static async Task<bool> HasAccessAsync(ISession session, IPermissionListService permissionService, int userId, string? area, string? controller, string? action)
    {
        if (userId <= 0)
            return false;

        var permissions = session.GetData<IEnumerable<PermissionList>>(UserPermissionsKey);
        var cachedUserId = session.GetInt32(UserPermissionsUserIdKey);
        if (permissions == null || cachedUserId != userId)
        {
            permissions = await permissionService.GetPermissionOfUserAsync(userId);
            session.SetData(UserPermissionsKey, permissions);
            session.SetInt32(UserPermissionsUserIdKey, userId);
        }

        return permissionService.HasAccess(permissions, area, controller, action);
    }

    public static void Clear(ISession session)
    {
        session.Remove(UserPermissionsKey);
        session.Remove(UserPermissionsUserIdKey);
        session.Remove(SystemRoutesKey);
        session.Remove(SystemRoutesUserIdKey);
        session.Remove(MenusKey);
        session.Remove(MenusUserIdKey);
    }
}
