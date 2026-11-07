using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Reports.Queries.GetReportOverview;

public sealed class GetReportOverviewQueryHandler
    : IRequestHandler<GetReportOverviewQuery, Result<ReportOverviewDto>>
{
    private readonly IReportRepository _reportRepository;

    public GetReportOverviewQueryHandler(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<Result<ReportOverviewDto>> Handle(
        GetReportOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterInput(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            DepartmentId: request.DepartmentId,
            ProjectId: request.FilterProjectId,
            EmployeeId: request.EmployeeId);

        var data = await _reportRepository.GetReportOverviewAsync(filter, cancellationToken);
        return Result.Success(data);
    }
}

