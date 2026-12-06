using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EnterpriseTaskManagement.API.Hubs;

[Authorize]
public sealed class ChatHub : Hub
{
    private readonly IMediator _mediator;
    private readonly IChatRepository _chats;
    private readonly IUserRepository _users;
    private readonly IProjectAccessService _projectAccess;
    private readonly ICurrentUser _currentUser;
    private readonly IChatConnectionTracker _tracker;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        IMediator mediator,
        IChatRepository chats,
        IUserRepository users,
        IProjectAccessService projectAccess,
        ICurrentUser currentUser,
        IChatConnectionTracker tracker,
        ILogger<ChatHub> logger)
    {
        _mediator = mediator;
        _chats = chats;
        _users = users;
        _projectAccess = projectAccess;
        _currentUser = currentUser;
        _tracker = tracker;
        _logger = logger;
    }

    public static string UserGroup(Guid userId) => $"user:{userId}";
    public static string ConversationGroup(Guid conversationId) => $"conversation:{conversationId}";
    public static string ProjectGroup(Guid projectId) => $"project:{projectId}";
    public const string ProjectsListGroup = "projects:list";

    private Guid? ResolveCurrentUserId()
    {
        if (_currentUser.UserId is Guid currentId && currentId != Guid.Empty)
            return currentId;

        if (Guid.TryParse(Context.UserIdentifier, out var identifierId) && identifierId != Guid.Empty)
            return identifierId;

        var rawClaim = Context.User?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                       ?? Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(rawClaim, out var claimId) && claimId != Guid.Empty
            ? claimId
            : null;
    }

    public override async Task OnConnectedAsync()
    {
        if (ResolveCurrentUserId() is Guid userId && userId != Guid.Empty)
        {
            var isFirst = _tracker.Add(userId, Context.ConnectionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));

            if (isFirst)
            {
                try
                {
                    await _users.UpdateLastSeenAsync(userId, DateTime.UtcNow, Context.ConnectionAborted);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to update LastSeenAt on connect for user {UserId}", userId);
                }

                await Clients.Others.SendAsync(
                    "UserPresenceChanged",
                    new { userId, isOnline = true, lastSeenAt = (DateTime?)null });
            }
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var affectedProjects = _tracker.RemoveConnectionFromAllProjects(Context.ConnectionId);
        foreach (var projectId in affectedProjects)
        {
            await BroadcastProjectViewersAsync(projectId, CancellationToken.None);
        }

        if (ResolveCurrentUserId() is Guid userId && userId != Guid.Empty)
        {
            var isLast = _tracker.Remove(userId, Context.ConnectionId);
            if (isLast)
            {
                var now = DateTime.UtcNow;
                try
                {
                    await _users.UpdateLastSeenAsync(userId, now, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to persist LastSeenAt on disconnect for user {UserId}", userId);
                }

                await Clients.Others.SendAsync(
                    "UserPresenceChanged",
                    new { userId, isOnline = false, lastSeenAt = (DateTime?)now });
            }
        }
        await base.OnDisconnectedAsync(exception);
    }

    public Task<IReadOnlyCollection<Guid>> GetOnlineUsers()
    {
        return Task.FromResult(_tracker.GetOnlineUsers());
    }

    public Task<IReadOnlyCollection<UserPresenceDto>> GetPresences()
    {
        return Task.FromResult(_tracker.GetAllPresences());
    }

    // =========================================================================
    // PROJECT / KANBAN REALTIME COLLABORATION ROOMS
    // =========================================================================

    public async Task<IReadOnlyCollection<ProjectViewerDto>> JoinProject(Guid projectId)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            throw new HubException("Unauthorized.");

        if (!await _projectAccess.CanAccessAsync(projectId, ProjectAction.View, Context.ConnectionAborted))
            throw new HubException("Bạn không có quyền truy cập dự án này.");

        await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId), Context.ConnectionAborted);
        _tracker.JoinProject(projectId, userId, Context.ConnectionId);

        var viewers = await ResolveProjectViewersAsync(projectId, Context.ConnectionAborted);
        await Clients.OthersInGroup(ProjectGroup(projectId))
            .SendAsync("ProjectViewersChanged", new { projectId, viewers }, Context.ConnectionAborted);

        return viewers;
    }

    public async Task LeaveProject(Guid projectId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ProjectGroup(projectId), Context.ConnectionAborted);
        _tracker.LeaveProject(projectId, Context.ConnectionId);
        await BroadcastProjectViewersAsync(projectId, Context.ConnectionAborted);
    }

    public Task JoinProjectsList()
        => Groups.AddToGroupAsync(Context.ConnectionId, ProjectsListGroup, Context.ConnectionAborted);

    public Task LeaveProjectsList()
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, ProjectsListGroup, Context.ConnectionAborted);

    private async Task BroadcastProjectViewersAsync(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var viewers = await ResolveProjectViewersAsync(projectId, cancellationToken);
            await Clients.Group(ProjectGroup(projectId))
                .SendAsync("ProjectViewersChanged", new { projectId, viewers }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to broadcast project viewers for {ProjectId}", projectId);
        }
    }

    private async Task<IReadOnlyCollection<ProjectViewerDto>> ResolveProjectViewersAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var viewerIds = _tracker.GetProjectViewerUserIds(projectId);
        if (viewerIds.Count == 0)
            return Array.Empty<ProjectViewerDto>();

        var names = await _chats.GetUserNamesAsync(viewerIds, cancellationToken);
        return viewerIds
            .Select(id => new ProjectViewerDto(
                id,
                names.TryGetValue(id, out var name) && !string.IsNullOrWhiteSpace(name) ? name : "Thành viên"))
            .ToArray();
    }

    // =========================================================================
    // CONVERSATION / CHAT METHODS
    // =========================================================================

    public async Task JoinConversation(Guid conversationId)
    {
        if (_currentUser.UserId is not Guid userId ||
            !await _chats.IsActiveMemberAsync(conversationId, userId, Context.ConnectionAborted))
            throw new HubException("You are not an active member of this conversation.");

        await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conversationId), Context.ConnectionAborted);
    }

    public Task LeaveConversation(Guid conversationId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, ConversationGroup(conversationId), Context.ConnectionAborted);

    public async Task<MessageListItem> SendMessage(
        Guid conversationId,
        string content,
        Guid? clientMessageId = null,
        Guid? replyToMessageId = null,
        List<Guid>? mentionedUserIds = null,
        List<Guid>? attachmentIds = null)
    {
        var result = await _mediator.Send(
            new SendMessageCommand(
                conversationId,
                content ?? string.Empty,
                clientMessageId,
                replyToMessageId,
                mentionedUserIds ?? new List<Guid>(),
                attachmentIds ?? new List<Guid>()),
            Context.ConnectionAborted);

        if (result.IsFailure) throw new HubException(result.Error.Description);
        return result.Value;
    }

    public async Task MarkAsRead(Guid conversationId, Guid lastMessageId)
    {
        var result = await _mediator.Send(new MarkReadCommand(conversationId, lastMessageId), Context.ConnectionAborted);
        if (result.IsFailure) throw new HubException(result.Error.Description);
    }

    public async Task Typing(Guid conversationId)
        => await BroadcastTyping(conversationId, true);

    public async Task StopTyping(Guid conversationId)
        => await BroadcastTyping(conversationId, false);

    private async Task BroadcastTyping(Guid conversationId, bool isTyping)
    {
        if (_currentUser.UserId is not Guid userId || !await _chats.IsActiveMemberAsync(conversationId, userId, Context.ConnectionAborted))
            throw new HubException("You are not an active member of this conversation.");
        await Clients.OthersInGroup(ConversationGroup(conversationId)).SendAsync("Typing", new { conversationId, userId, isTyping }, Context.ConnectionAborted);
    }
}
