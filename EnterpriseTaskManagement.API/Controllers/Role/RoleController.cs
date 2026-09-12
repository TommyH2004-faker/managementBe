using EnterpriseTaskManagement.Application.Features.Roles.CreateRole;
using EnterpriseTaskManagement.Application.Features.Roles.GetRoles;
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
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRolesQuery(), cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        // Note: For 201 Created we could write a specific HandleResultCreated method, 
        // but to keep it simple, we use HandleResult which returns 200 Ok.
        return HandleResult(result);
    }

    // Note: Other Role endpoints like GetById, Update, Delete, AssignPermission, RemovePermission
    // will be implemented similarly.
}
