using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetCustomReport;

[AuthorizePermission(PermissionConstants.Report.View)]
public sealed record GetCustomReportQuery(
    string GroupBy = "project",
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? DepartmentId = null,
    Guid? FilterProjectId = null,
    Guid? EmployeeId = null)
    : IRequest<Result<IReadOnlyList<CustomReportRowDto>>>;

public sealed class GetCustomReportQueryHandler
    : IRequestHandler<GetCustomReportQuery, Result<IReadOnlyList<CustomReportRowDto>>>
{
    private readonly IReportRepository _reportRepository;

    public GetCustomReportQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<IReadOnlyList<CustomReportRowDto>>> Handle(
        GetCustomReportQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var rows = await _reportRepository.GetCustomReportAsync(
            filter,
            request.GroupBy ?? "project",
            cancellationToken);

        return Result.Success(rows);
    }
}

