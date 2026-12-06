namespace EnterpriseTaskManagement.API.Controllers;

public sealed record RefreshTokenRequest(
    string? AccessToken = null);