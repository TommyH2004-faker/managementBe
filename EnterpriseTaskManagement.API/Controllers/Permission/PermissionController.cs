
using EnterpriseTaskManagement.Application.Authorization.Permissions.Queries.GetPermissions;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.CreatePermisson;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.DeletePermission;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/permissions")]
[ApiController]
[Authorize]
public class PermissionController : ApiController
{
    private readonly IMediator _mediator;

    public PermissionController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Permission.View)]
    public async Task<IActionResult> GetPermissions(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetPermissionsQuery(
                pageNumber,
                pageSize,
                search,
                sortBy,
                sortDescending),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.Permission.Create)]
    public async Task<IActionResult> CreatePermission(
        [FromBody] CreatePermissionCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = PermissionConstants.Permission.Delete)]
    public async Task<IActionResult> DeletePermission(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeletePermissionCommand(id),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Permission.Update)]
    public async Task<IActionResult> UpdatePermission(
        [FromRoute] Guid id,
        [FromBody] UpdatePermissionCommand command,
        CancellationToken cancellationToken)
    {
        command = command with
        {
            Id = id
        };

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }
}
