using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Projects;

public sealed record ProjectMemberAddedEvent(
    Guid ProjectId,
    Guid AddedUserId,
    Guid ActorUserId,
    string ProjectName) : INotification;

public sealed record ProjectMemberRemovedEvent(
    Guid ProjectId,
    Guid RemovedUserId,
    Guid ActorUserId,
    string ProjectName) : INotification;

public sealed record ProjectStatusChangedEvent(
    Guid ProjectId,
    Guid ActorUserId,
    string ProjectName,
    string FromStatus,
    string ToStatus) : INotification;
