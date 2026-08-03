using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Abstractions.Authentication;

public interface ITokenFactory
{
    /// <summary>
    /// Sinh Refresh Token ngẫu nhiên.
    /// </summary>
    RefreshTokenResult GenerateRefreshToken(
        Guid userId,
        Guid sessionId,
        string ipAddress);

    /// <summary>
    /// Hash Refresh Token trước khi lưu DB.
    /// </summary>
    string Hash(string token);

    /// <summary>
    /// Kiểm tra Refresh Token.
    /// </summary>
    bool Verify(
        string token,
        string tokenHash);
}