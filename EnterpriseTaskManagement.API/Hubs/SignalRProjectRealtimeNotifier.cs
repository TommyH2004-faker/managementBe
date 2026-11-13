using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class SignalRProjectRealtimeNotifier : IProjectRealtimeNotifier
{
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly ILogger<SignalRProjectRealtimeNotifier> _logger;

    public SignalRProjectRealtimeNotifier(
        IHubContext<ChatHub> hubContext,
        ILogger<SignalRProjectRealtimeNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyProjectChangedAsync(
        ProjectRealtimeEvent payload,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients
                .Group(ChatHub.ProjectGroup(payload.ProjectId))
                .SendAsync("ProjectRealtimeChanged", payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to broadcast ProjectRealtimeChanged ({EventType}) for project {ProjectId}",
                payload.EventType,
                payload.ProjectId);
        }
    }

    public async Task NotifyProjectsListChangedAsync(
        Guid projectId,
        string eventType,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients
                .Group(ChatHub.ProjectsListGroup)
                .SendAsync(
                    "ProjectsListChanged",
                    new
                    {
                        projectId,
                        eventType,
                        actorUserId,
                        occurredAtUtc = DateTime.UtcNow
                    },
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to broadcast ProjectsListChanged ({EventType}) for project {ProjectId}",
                eventType,
                projectId);
        }
    }
}

