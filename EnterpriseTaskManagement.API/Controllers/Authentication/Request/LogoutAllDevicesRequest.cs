namespace EnterpriseTaskManagement.API.Controllers;
public sealed record LogoutAllDevicesRequest(
    string? Reason = null);