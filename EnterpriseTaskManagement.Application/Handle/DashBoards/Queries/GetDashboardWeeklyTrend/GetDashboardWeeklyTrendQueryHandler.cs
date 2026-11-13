using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardWeeklyTrend;

public sealed class GetDashboardWeeklyTrendQueryHandler
    : IRequestHandler<
        GetDashboardWeeklyTrendQuery,
        Result<DashboardWeeklyTrendResponse>>
{
    private readonly IDashboardRepository _dashboardRepository;

    public GetDashboardWeeklyTrendQueryHandler(
        IDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<Result<DashboardWeeklyTrendResponse>> Handle(
        GetDashboardWeeklyTrendQuery request,
        CancellationToken cancellationToken)
    {
        var weeklyTrend = await _dashboardRepository.GetWeeklyTrendAsync(
            cancellationToken,
            request.NumberOfWeeks,
            request.FromDate,
            request.ToDate);

        return Result.Success(weeklyTrend);
    }
}

