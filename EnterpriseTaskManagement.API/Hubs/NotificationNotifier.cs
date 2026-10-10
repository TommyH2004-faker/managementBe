
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class NotificationNotifier : INotificationNotifier
{
    private readonly IHubContext<ChatHub> _hub;

    public NotificationNotifier(IHubContext<ChatHub> hub) => _hub = hub;

    public Task NotificationReceivedAsync(
        Guid userId,
        NotificationItem item,
        CancellationToken cancellationToken)
        => _hub.Clients
            .Group(ChatHub.UserGroup(userId))
            .SendAsync("NotificationReceived", item, cancellationToken);
}