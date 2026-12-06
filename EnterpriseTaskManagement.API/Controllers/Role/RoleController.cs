using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Roles.Command.DeleteRole;
using EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;
using EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
using EnterpriseTaskManagement.Application.Features.Roles.CreateRole;
using EnterpriseTaskManagement.Application.Features.Roles.GetRoles;
using EnterpriseTaskManagement.Application.Features.Roles.Queries.GetRolePermission;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/roles")]
[ApiController]
[Authorize]
public class RoleController : ApiController
{
    private readonly IMediator _mediator;

    public RoleController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Role.View)]
    public async Task<IActionResult> GetRoles(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = "DisplayName",
        [FromQuery] bool sortDescending = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetRolesQuery(pageNumber, pageSize, search, sortBy, sortDescending),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Role.Delete)]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteRoleCommand(id), cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.Role.Create)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Role.Update)]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateRoleCommand(id, command.Code, command.DisplayName, command.Description), cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}/permissions")]
    [Authorize(Policy = PermissionConstants.Role.View)]
    public async Task<IActionResult> GetRolePermissions(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRolePermissionsQuery(id), cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = PermissionConstants.Role.AssignPermission)]
    public async Task<IActionResult> UpdateRolePermissions(Guid id, [FromBody] UpdateRolePermissionsCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateRolePermissionsCommand(id, command.PermissionIds), cancellationToken);
        return HandleResult(result);
    }
}
