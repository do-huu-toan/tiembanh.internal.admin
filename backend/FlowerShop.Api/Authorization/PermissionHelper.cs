using System.Security.Claims;

namespace FlowerShop.Api.Authorization;

public static class PermissionHelper
{
    public static bool CanAccess(ClaimsPrincipal user, string permission)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var permissions = user.FindFirstValue("permissions") ?? string.Empty;
        return permissions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}
