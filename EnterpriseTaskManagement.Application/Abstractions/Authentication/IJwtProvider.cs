using System.Security.Claims;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Abstractions.Authentication;

public interface IJwtProvider
{
    /// <summary>
    /// Sinh JWT Access Token.
    /// </summary>
    string GenerateAccessToken(
        User user,
        IEnumerable<Role> roles,
        IEnumerable<Permission> permissions,
        Guid sessionId,
        Guid sessionToken);

    /// <summary>
    /// Đọc Claims từ Access Token đã hết hạn.
    /// Dùng cho Refresh Token Rotation.
    /// </summary>
    ClaimsPrincipal? GetPrincipalFromExpiredToken(
        string accessToken);
}