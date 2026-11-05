using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Handle.Department.command.Delete;
using EnterpriseTaskManagement.Application.Handle.Department.command.Update;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Department;
[Route("department")]
[Route("api/v1/departments")]
[Authorize]
public class DepartmentController : ControllerBase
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

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new
        {
            message = "Tạo phòng ban thành công",
            data = result.Value,
        });
    }
    [HttpGet("get-all")]
    public async Task<IActionResult> GetAllDepartments(
        [FromQuery] GetAllDepartmentQueries query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            query,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new
        {
            message = "Lấy danh sách phòng ban thành công",
            data = result.Value,
        });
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

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new
        {
            message = "Lấy thông tin phòng ban thành công",
            data = result.Value,
        });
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

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new
        {
            message = "Cập nhật phòng ban thành công",
            data = result.Value,
        });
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

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new
        {
            message = "Xóa phòng ban thành công",
            data = result.Value,
        });
    }
}