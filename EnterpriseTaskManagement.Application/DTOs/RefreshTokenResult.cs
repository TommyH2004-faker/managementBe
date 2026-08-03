namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record RefreshTokenResult(
    string Token,
    string TokenHash,
    DateTime ExpiresAt,
    Guid SessionId);