namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record EmployeeSearchItem(
    Guid UserId,
    string FullName,
    string Username,
    string? AvatarUrl,
    Guid? DepartmentId,
    string? DepartmentName);
