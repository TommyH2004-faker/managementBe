using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public interface ITaskChangeEvent : INotification
{
    Guid TaskId { get; }
    Guid ProjectId { get; }
    Guid ActorUserId { get; }
    string TaskTitle { get; }
    string NotificationCode { get; }
}

public sealed record TaskCreatedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    IReadOnlyCollection<Guid> AssigneeEmployeeIds) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_CREATED";
}

public sealed record TaskUpdatedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    IReadOnlyCollection<string> ChangedFields,
    string? Changes,
    IReadOnlyList<FieldChange>? FieldChanges = null) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_UPDATED";
}

public sealed record TaskDeletedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    IReadOnlyCollection<Guid> RecipientUserIds) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_DELETED";
}

public sealed record TasksBulkImportedEvent(
    Guid ProjectId,
    Guid BoardId,
    string ProjectName,
    Guid ActorUserId,
    Guid ProjectManagerId,
    int TotalImportedCount) : INotification;

public sealed record TaskChecklistItemToggledEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    string ChecklistTitle,
    bool IsCompleted,
    Guid ActorUserId) : ITaskChangeEvent
{
    public string ItemContent => ChecklistTitle;
    public string NotificationCode => IsCompleted ? "TASK_CHECKLIST_COMPLETED" : "TASK_CHECKLIST_REOPENED";
}

public sealed record TaskAttachmentAddedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    string FileName,
    Guid ActorUserId) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_ATTACHMENT_ADDED";
}
