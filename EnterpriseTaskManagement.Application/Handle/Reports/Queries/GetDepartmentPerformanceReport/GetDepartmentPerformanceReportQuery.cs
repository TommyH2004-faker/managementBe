using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetDepartmentPerformanceReport;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetDepartmentPerformanceReportQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<IReadOnlyList<DepartmentPerformanceReportItemDto>>>;

public sealed class GetDepartmentPerformanceReportQueryHandler
    : IRequestHandler<GetDepartmentPerformanceReportQuery, Result<IReadOnlyList<DepartmentPerformanceReportItemDto>>>
{
    private readonly IReportRepository _reportRepository;

    public GetDepartmentPerformanceReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<IReadOnlyList<DepartmentPerformanceReportItemDto>>> Handle(
        GetDepartmentPerformanceReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var items = await _reportRepository.GetDepartmentPerformanceReportAsync(filter, cancellationToken);
        return Result.Success(items);
    }
}

