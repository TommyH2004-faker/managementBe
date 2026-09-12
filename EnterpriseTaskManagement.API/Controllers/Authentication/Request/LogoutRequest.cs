namespace EnterpriseTaskManagement.API.Controllers;
public sealed record LogoutRequest(
    string? Reason = null);