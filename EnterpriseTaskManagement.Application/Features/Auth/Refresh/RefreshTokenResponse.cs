namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed record RefreshTokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RawRefreshToken,
    string[] Roles,
    string[] Permissions,
    bool MustChangePassword);