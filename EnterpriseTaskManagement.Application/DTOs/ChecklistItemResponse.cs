namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record ChecklistItemResponse(
    Guid Id,
    Guid ChecklistId,
    string Content,
    int OrderIndex,
    bool IsCompleted,
    DateTime? CompletedAt
);