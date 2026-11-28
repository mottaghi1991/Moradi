using Microsoft.AspNetCore.Http;

namespace Application.Admin;

public static class AuthorizationSessionCache
{
    public const string UserPermissionsKey = "UserPermission";
    public const string UserPermissionsUserIdKey = "UserPermissionUserId";
    public const string SystemRoutesKey = "SystemRoutes";
    public const string SystemRoutesUserIdKey = "SystemRoutesUserId";
    public const string MenusKey = "menus";
    public const string MenusUserIdKey = "menusUserId";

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
