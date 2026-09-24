namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record TaskCommentResponse(
    Guid Id,
    Guid TaskId,
    Guid EmployeeId,
    string Content,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool IsEdited
);