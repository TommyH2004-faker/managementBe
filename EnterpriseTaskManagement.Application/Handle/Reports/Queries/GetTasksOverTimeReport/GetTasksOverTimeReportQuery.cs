using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetTasksOverTimeReport;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetTasksOverTimeReportQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<TasksOverTimeReportDto>>;

public sealed class GetTasksOverTimeReportQueryHandler
    : IRequestHandler<GetTasksOverTimeReportQuery, Result<TasksOverTimeReportDto>>
{
    private readonly IReportRepository _reportRepository;

    public GetTasksOverTimeReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<TasksOverTimeReportDto>> Handle(
        GetTasksOverTimeReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var data = await _reportRepository.GetTasksOverTimeReportAsync(filter, cancellationToken);
        return Result.Success(data);
    }
}

