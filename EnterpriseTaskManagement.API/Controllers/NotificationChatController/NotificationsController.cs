using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkAllNotificationsReadCommand;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkNotificationReadCommand;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetNotificationsQuery;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetUnreadCountQuery;
using EnterpriseTaskManagement.Application.Features.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController : ApiController
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator) => _mediator = mediator;

    private static string NormalizeKind(string? kind)
        => string.Equals(kind, "mention", StringComparison.OrdinalIgnoreCase)
            ? "mention"
            : "general";

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] string? kind,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetNotificationsQuery(NormalizeKind(kind), page, pageSize),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUnreadCountQuery(), cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new MarkNotificationReadCommand(id),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(
        [FromQuery] string? kind,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new MarkAllNotificationsReadCommand(NormalizeKind(kind)),
            cancellationToken);

        return HandleResult(result);
    }
    
[HttpGet("system")]

public async Task<IActionResult> GetSystemNotifications(
    [FromQuery] string? kind = "general",
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    CancellationToken cancellationToken = default)
{
    var result = await _mediator.Send(
        new GetSystemNotificationsQuery(kind, page, pageSize),
        cancellationToken);

    return HandleResult(result);
}

}