using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Common.Security;

internal static class UserAccessRules
{
    public static bool IsSuperAdmin(User? user) =>
        user?.UserRoles.Any(userRole =>
            string.Equals(
                userRole.Role?.Code.Value,
                "SUPER_ADMIN",
                StringComparison.OrdinalIgnoreCase)) == true;

    public static bool HasPermission(User? user, string permissionCode) =>
        user?.UserRoles
            .Where(userRole => userRole.Role is not null)
            .SelectMany(userRole => userRole.Role!.RolePermissions)
            .Any(rolePermission =>
                string.Equals(
                    rolePermission.Permission?.Code.Value,
                    permissionCode,
                    StringComparison.OrdinalIgnoreCase)) == true;

    public static async Task RevokeSessionsAsync(
        IUserSessionRepository sessions,
        Guid userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var activeSessions = await sessions.GetAllActiveSessionsByUserIdAsync(
            userId,
            cancellationToken);

        foreach (var session in activeSessions)
        {
            session.End(reason);
            sessions.Update(session);
        }
    }
}
