using System.Text;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.BulkImportEmployees;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPagedEmployees;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPendingAccounts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/employees")]
[ApiController]
[Authorize]
public sealed class EmployeeController : ApiController
{
    private readonly IMediator _mediator;

    public EmployeeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("pending-accounts")]
    [Authorize(Policy = PermissionConstants.Employee.Create)]
    public async Task<IActionResult> GetPendingAccounts(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetPendingAccountsQuery(),
            cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("next-code")]
    [Authorize(Policy = PermissionConstants.Employee.Create)]
    public async Task<IActionResult> GetNextEmployeeCode(
        [FromServices] EnterpriseTaskManagement.Application.Repositories.IEmployeeProfileRepository employeeRepository,
        CancellationToken cancellationToken)
    {
        var nextCode = await employeeRepository.GenerateNextEmployeeCodeAsync(cancellationToken);
        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            data = nextCode
        });
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.Employee.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet]
    [Authorize(Policy = PermissionConstants.Employee.View)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetAllEmployeesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionConstants.Employee.View)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetPagedEmployeesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{employeeId:guid}")]
    [Authorize(Policy = PermissionConstants.Employee.Update)]
    public async Task<IActionResult> Update(
        Guid employeeId,
        [FromBody] UpdateEmployeeCommand command,
        CancellationToken cancellationToken)
    {
        command.EmployeeId = employeeId;

        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{employeeId:guid}")]
    [Authorize(Policy = PermissionConstants.Employee.Delete)]
    public async Task<IActionResult> Delete(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new DeleteEmployeeCommand(employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpPost("import")]
    [Authorize(Policy = PermissionConstants.Employee.Create)]
    public async Task<IActionResult> Import(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return HandleResult(
                Domain.Common.Results.Result.Failure(
                    new Domain.Common.Results.Error(
                        "File.Empty",
                        "Vui lòng chọn tệp CSV hoặc Excel (.xlsx) hợp lệ.",
                        Domain.Enums.ErrorType.Validation)));
        }

        using var stream = file.OpenReadStream();
        var command = new BulkImportEmployeesCommand(stream, file.FileName);
        var result = await _mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("import/template")]
    [Authorize(Policy = PermissionConstants.Employee.Create)]
    public IActionResult DownloadTemplate()
    {
        var csv = "EmployeeCode,FullName,Email,PhoneNumber,DepartmentCode,PositionCode\r\n" +
                  "NV001,Nguyen Van A,nguyenvana@company.com,0912345678,IT,DEV\r\n" +
                  "NV002,Tran Thi B,tranthib@company.com,0987654321,HR,HR_EXEC\r\n";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "Mau_Import_NhanSu.csv");
    }
}