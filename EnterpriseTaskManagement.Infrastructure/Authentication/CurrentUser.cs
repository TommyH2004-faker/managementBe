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
}