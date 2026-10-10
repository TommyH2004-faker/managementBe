namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record LastMessageItem(
    Guid Id,
    Guid SenderId,
    string? Content,
    DateTime SentAt,
    bool IsDeleted);
