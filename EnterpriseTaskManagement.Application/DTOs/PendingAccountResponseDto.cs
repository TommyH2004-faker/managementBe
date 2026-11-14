namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record PendingAccountResponseDto(
    Guid UserId,
    string Username,
    string Email,
    string FullName,
    bool IsEmailVerified,
    string Status,
    DateTime CreatedAt);

