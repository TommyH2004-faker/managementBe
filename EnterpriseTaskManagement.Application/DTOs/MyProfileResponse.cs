namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record MyProfileResponse(
    UserProfileDto User,
    EmployeeProfileDto? Employee);

public sealed record UserProfileDto(
    Guid Id,
    string Username,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    string? AvatarUrl,
    string? PhoneNumber,
    int Gender,
    DateTime? DateOfBirth);

public sealed record EmployeeProfileDto(
    Guid UserId,
    string EmployeeCode,
    string FullName,
    string Email,
    Guid DepartmentId,
    string? DepartmentName,
    Guid PositionId,
    string? PositionName,
    DateTime? JoinedDate,
    bool IsActive);