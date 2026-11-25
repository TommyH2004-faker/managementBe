using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetProjectProgressReport;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetProjectProgressReportQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<IReadOnlyList<ProjectProgressReportItemDto>>>;

public sealed class GetProjectProgressReportQueryHandler
    : IRequestHandler<GetProjectProgressReportQuery, Result<IReadOnlyList<ProjectProgressReportItemDto>>>
{
    private readonly IReportRepository _reportRepository;

    public GetProjectProgressReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<IReadOnlyList<ProjectProgressReportItemDto>>> Handle(
        GetProjectProgressReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var items = await _reportRepository.GetProjectProgressReportAsync(filter, cancellationToken);
        return Result.Success(items);
    }
}

