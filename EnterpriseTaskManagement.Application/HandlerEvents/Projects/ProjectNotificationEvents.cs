using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Projects;

public sealed record FieldChange(
    string Field,
    string OldValue,
    string NewValue);

public sealed record ProjectMemberAddedEvent(
    Guid ProjectId,
    Guid AddedUserId,
    Guid ActorUserId,
    string ProjectName) : INotification;

public sealed record ProjectMemberRemovedEvent(
    Guid ProjectId,
    Guid RemovedUserId,
    Guid ActorUserId,
    string ProjectName,
    Guid? ProjectManagerUserId = null,
    string? RemovedMemberName = null,
    string? TaskAction = null,
    Guid? ReassignedToUserId = null,
    string? ReassignedToName = null,
    IReadOnlyList<string>? AffectedTaskTitles = null) : INotification;

public sealed record ProjectStatusChangedEvent(
    Guid ProjectId,
    Guid ActorUserId,
    string ProjectName,
    string FromStatus,
    string ToStatus) : INotification;

public sealed record ProjectUpdatedEvent(
    Guid ProjectId,
    Guid ActorUserId,
    string ProjectName,
    IReadOnlyList<FieldChange> FieldChanges) : INotification;
