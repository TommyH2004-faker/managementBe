namespace EnterpriseTaskManagement.Application.Features.Auth.Login;

public record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string AntiCsrfToken,
    string[] Roles,
    string[] Permissions,
    string? RawRefreshToken,
    bool MustChangePassword);