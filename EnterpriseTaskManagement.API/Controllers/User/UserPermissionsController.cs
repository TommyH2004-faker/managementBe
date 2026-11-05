using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserRoleQueries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Authorization;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UserPermissionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public UserPermissionsController(IMediator mediator)
    {
        _mediator = mediator;
    }   


    [HttpGet("{userId}/permissions")]
public async Task<IActionResult> GetUserPermissions(
    Guid userId,
    CancellationToken cancellationToken)
{
    var result = await _mediator.Send(
        new GetUserPermissionsQuery(userId),
        cancellationToken);

    if (result.IsFailure)
    {
        return BadRequest(result.Error);
    }

    return Ok(result.Value);
}
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetUserRolesQuery(userId),
            cancellationToken);

        return Ok(result);
    }
    [HttpPut("{userId}/access")]
    public async Task<IActionResult> UpdateUserAccess(
        Guid userId,
        [FromBody] UpdateUserAccessRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUserAccessCommand(
            userId,
            request.Username,
            request.Email,
            request.FullName,
            request.Status,
            request.RoleIds,
            request.RolePermissions);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result);
    }
        public sealed record UpdateUserAccessRequest(
        string Username,
        string Email,
        string FullName,
        int Status,
        IReadOnlyCollection<Guid> RoleIds,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<Guid>> RolePermissions
    );
    [HttpGet("/users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUsersQuery(
            pageNumber,
            pageSize,
            search,
            sortBy,
            sortDescending);

        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }
}