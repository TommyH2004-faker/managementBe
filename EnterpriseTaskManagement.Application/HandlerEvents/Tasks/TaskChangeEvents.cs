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
    string? Changes) : ITaskChangeEvent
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

public sealed record TaskPriorityChangedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    string OldPriority,
    string NewPriority) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_PRIORITY_CHANGED";
}

public sealed record TaskDueDateChangedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    DateTime? OldDueDate,
    DateTime? NewDueDate) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_DUE_DATE_CHANGED";
}

public sealed record TaskAttachmentChangedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    string FileName,
    bool Deleted) : ITaskChangeEvent
{
    public string NotificationCode => Deleted ? "TASK_ATTACHMENT_DELETED" : "TASK_ATTACHMENT_ADDED";
}

public sealed record TaskChecklistChangedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    string ChecklistTitle,
    string Action) : ITaskChangeEvent
{
    public string NotificationCode => "TASK_CHECKLIST_CHANGED";
}

public sealed record TaskLabelChangedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    string LabelName,
    bool Removed) : ITaskChangeEvent
{
    public string NotificationCode => Removed ? "TASK_LABEL_REMOVED" : "TASK_LABEL_ADDED";
}
