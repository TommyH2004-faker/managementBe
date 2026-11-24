using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Http;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            var user = GetAuthenticatedUser();

            if (user is null)
                return null;

            var userIdValue =
                user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return Guid.TryParse(userIdValue, out var userId)
                ? userId
                : null;
        }
    }

    public Guid? EmployeeId => GetGuidClaim("employee_id") ?? UserId;

    public Guid? DepartmentId => GetGuidClaim("department_id");

    public IReadOnlyCollection<string> Roles =>
        GetAuthenticatedUser()?.FindAll(ClaimTypes.Role)
            .Select(x => x.Value)
            .ToArray()
        ?? Array.Empty<string>();

    public bool IsAdmin =>
        Roles.Any(x =>
        {
            var role = x.Replace("_", string.Empty)
                .Replace("-", string.Empty)
                .Trim();

            return string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "ADMINS", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "SUPERADMIN", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "ADMINISTRATOR", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "SYSTEM", StringComparison.OrdinalIgnoreCase);
        });

    public Guid? SessionId
    {
        get
        {
            var user = GetAuthenticatedUser();

            if (user is null)
                return null;

            var sessionIdValue =
                user.FindFirst("session_id")?.Value;

            return Guid.TryParse(sessionIdValue, out var sessionId)
                ? sessionId
                : null;
        }
    }

    public Guid? SessionToken
    {
        get
        {
            var user = GetAuthenticatedUser();

            if (user is null)
                return null;

            var sessionTokenValue =
                user.FindFirst("session_token")?.Value;

            return Guid.TryParse(sessionTokenValue, out var sessionToken)
                ? sessionToken
                : null;
        }
    }

    private ClaimsPrincipal? GetAuthenticatedUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;

        return user?.Identity?.IsAuthenticated == true
            ? user
            : null;
    }

    private Guid? GetGuidClaim(string claimType)
    {
        var value = GetAuthenticatedUser()?.FindFirst(claimType)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}