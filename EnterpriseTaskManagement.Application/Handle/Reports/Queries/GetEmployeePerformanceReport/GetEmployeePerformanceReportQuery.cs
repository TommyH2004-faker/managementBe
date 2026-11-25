using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetEmployeePerformanceReport;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetEmployeePerformanceReportQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<IReadOnlyList<EmployeePerformanceReportItemDto>>>;

public sealed class GetEmployeePerformanceReportQueryHandler
    : IRequestHandler<GetEmployeePerformanceReportQuery, Result<IReadOnlyList<EmployeePerformanceReportItemDto>>>
{
    private readonly IReportRepository _reportRepository;

    public GetEmployeePerformanceReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<IReadOnlyList<EmployeePerformanceReportItemDto>>> Handle(
        GetEmployeePerformanceReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var items = await _reportRepository.GetEmployeePerformanceReportAsync(filter, cancellationToken);
        return Result.Success(items);
    }
}

