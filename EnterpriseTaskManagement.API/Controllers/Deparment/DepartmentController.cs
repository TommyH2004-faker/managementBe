using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Handle.Department.command.AddMember;
using EnterpriseTaskManagement.Application.Handle.Department.command.Delete;
using EnterpriseTaskManagement.Application.Handle.Department.command.RemoveMember;
using EnterpriseTaskManagement.Application.Handle.Department.command.Update;
using EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberRole;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetDepartmentMembers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Department;

[Route("department")]
[Route("api/v1/departments")]
[Authorize]
public class DepartmentController : ApiController
{
    private readonly IMediator _mediator;

    public DepartmentController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateDepartment(
        [FromBody] CreateDepartmentCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("get-all")]
    public async Task<IActionResult> GetAllDepartments(
        [FromQuery] GetAllDepartmentQueries query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            query,
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("get_by_id/{departmentId:guid}")]
    public async Task<IActionResult> GetByIdDepartment(
        [FromRoute] Guid departmentId,
        CancellationToken cancellationToken)
    {
        var query = new GetByIdDepartmentQueries(departmentId);

        var result = await _mediator.Send(
            query,
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPut("update/{departmentId:guid}")]
    public async Task<IActionResult> UpdateDepartment(
        [FromRoute] Guid departmentId,
        [FromBody] UpdateDepartmentCommand command,
        CancellationToken cancellationToken)
    {
        if (departmentId != command.Id)
        {
            return BadRequest(new
            {
                message = "ID phòng ban trong URL không khớp với ID trong body",
            });
        }

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }

    [HttpDelete("delete/{departmentId:guid}")]
    public async Task<IActionResult> DeleteDepartment(
        [FromRoute] Guid departmentId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteDepartmentByIdCommand(departmentId);

        var result = await _mediator.Send(
            command,
            cancellationToken);

        return HandleResult(result);
    }

    // ============================================================
    // DEPARTMENT MEMBERS (MEMBER MANAGEMENT)
    // ============================================================

    [HttpGet("{departmentId:guid}/members")]
    public async Task<IActionResult> GetMembers(
        [FromRoute] Guid departmentId,
        CancellationToken cancellationToken)
    {
        var query = new GetDepartmentMembersQuery(departmentId);
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{departmentId:guid}/members")]
    public async Task<IActionResult> AddMember(
        [FromRoute] Guid departmentId,
        [FromBody] AddDepartmentMemberRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddDepartmentMemberCommand(
            departmentId,
            request.UserId,
            request.Role);

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{departmentId:guid}/members/{userId:guid}/role")]
    public async Task<IActionResult> UpdateMemberRole(
        [FromRoute] Guid departmentId,
        [FromRoute] Guid userId,
        [FromBody] UpdateDepartmentMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateDepartmentMemberRoleCommand(
            departmentId,
            userId,
            request.Role);

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{departmentId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(
        [FromRoute] Guid departmentId,
        [FromRoute] Guid userId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveDepartmentMemberCommand(
            departmentId,
            userId);

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }
}
