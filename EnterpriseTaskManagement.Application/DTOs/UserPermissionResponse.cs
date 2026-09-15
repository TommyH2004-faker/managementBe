public sealed record UserPermissionResponse(
    Guid Id,
    string Code,
    string Module,
    string Action,
    string DisplayName,
    string Description);