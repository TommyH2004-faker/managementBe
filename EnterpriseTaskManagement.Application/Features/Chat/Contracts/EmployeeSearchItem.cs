namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record EmployeeSearchItem(
    Guid UserId,
    string FullName,
    string? AvatarUrl);
