using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.ExportReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetCustomReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetDepartmentPerformanceReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetEmployeePerformanceReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetProjectProgressReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetReportOverview;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetTasksOverTimeReport;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[Route("api/v1/reports")]
[Authorize(Policy = PermissionConstants.Report.View)]
public sealed class ReportsController : ApiController
{
    private readonly IMediator _mediator;

    public ReportsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetReportOverviewQuery(
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("projects")]
    public async Task<IActionResult> GetProjectProgress(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetProjectProgressReportQuery(
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("employees")]
    public async Task<IActionResult> GetEmployeePerformance(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetEmployeePerformanceReportQuery(
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("tasks-over-time")]
    public async Task<IActionResult> GetTasksOverTime(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetTasksOverTimeReportQuery(
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartmentPerformance(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetDepartmentPerformanceReportQuery(
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("custom")]
    public async Task<IActionResult> GetCustomReport(
        [FromQuery] string groupBy = "project",
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetCustomReportQuery(
                GroupBy: groupBy,
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("export")]
    [Authorize(Policy = PermissionConstants.Report.Export)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] string format = "excel",
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new ExportReportQuery(
                Format: format,
                FromDate: fromDate,
                ToDate: toDate,
                DepartmentId: departmentId,
                FilterProjectId: projectId,
                EmployeeId: employeeId),
            cancellationToken);

        if (result.IsFailure)
            return HandleResult(result);

        var file = result.Value!;
        return File(file.Content, file.ContentType, file.FileName);
    }
}

