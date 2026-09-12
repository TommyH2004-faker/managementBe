using EnterpriseTaskManagement.Application.Features.Permissions.GetPermissions;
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
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetPermissionsQuery(), cancellationToken);
        return HandleResult(result);
    }
}
