using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllSessions;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/auth/sessions")]
[ApiController]
[Authorize]
public sealed class SessionManagementController : ApiController
{
    private readonly IMediator _mediator;

    public SessionManagementController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Auth.ViewActiveSession)]
    public async Task<IActionResult> GetSessions(
        [FromQuery] GetSessionManagementQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{sessionId:guid}/revoke")]
    [Authorize(Policy = PermissionConstants.Auth.RevokeSession)]
    public async Task<IActionResult> RevokeSession(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new RevokeSessionCommand(sessionId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("{userId:guid}/revoke-all")]
    [Authorize(Policy = PermissionConstants.Auth.RevokeSession)]
    public async Task<IActionResult> RevokeAllUserSessions(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new RevokeAllUserSessionsCommand(userId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("revoke-all")]
    [Authorize(Policy = PermissionConstants.Auth.RevokeAllSessions)]
    public async Task<IActionResult> RevokeAllSessions(
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RevokeAllSessionsCommand(),
            cancellationToken);

        return HandleResult(result);
    }
}