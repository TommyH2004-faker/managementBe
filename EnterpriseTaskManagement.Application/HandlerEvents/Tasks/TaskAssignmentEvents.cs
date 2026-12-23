using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

public sealed record TaskUnassignedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    IReadOnlyCollection<Guid> RemovedAssigneeEmployeeIds,
    bool NotifyOwnersOnly = false,
    Guid? RemovedMemberUserId = null) : INotification;

public sealed record TaskCompletedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ActorUserId,
    bool IsApproved = false) : INotification;

public sealed record TaskSubmittedForReviewEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid SubmittedByUserId,
    Guid ReviewCycleId) : INotification;

public sealed record TaskReopenedEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    Guid ReopenedByUserId) : INotification;

public sealed record TaskWithdrawnFromReviewEvent(
    Guid TaskId,
    Guid ProjectId,
    Guid BoardId,
    string TaskTitle,
    string TargetColumnName,
    Guid ActorUserId) : INotification;
