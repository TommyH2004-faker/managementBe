using EnterpriseTaskManagement.Application.DTOs;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetTaskChecklists;

public sealed record ChecklistResponse(
    Guid Id,
    Guid TaskId,
    string Title,
    bool IsCompleted,
    IReadOnlyList<ChecklistItemResponse> Items
);