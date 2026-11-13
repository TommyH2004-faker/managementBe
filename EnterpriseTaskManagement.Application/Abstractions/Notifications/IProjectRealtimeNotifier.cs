namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public sealed record ProjectRealtimeEvent(
    Guid ProjectId,
    string EventType,
    Guid? BoardId,
    Guid? TaskId,
    Guid? ActorUserId,
    string? ActorName,
    DateTime OccurredAtUtc);

public sealed record ProjectViewerDto(
    Guid UserId,
    string FullName);

public interface IProjectRealtimeNotifier
{
    Task NotifyProjectChangedAsync(
        ProjectRealtimeEvent payload,
        CancellationToken cancellationToken = default);

    Task NotifyProjectsListChangedAsync(
        Guid projectId,
        string eventType,
        Guid? actorUserId,
        CancellationToken cancellationToken = default);
}

