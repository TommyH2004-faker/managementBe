using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardWeeklyTrend;

public sealed record GetDashboardWeeklyTrendQuery(
    int NumberOfWeeks = 4,
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<Result<DashboardWeeklyTrendResponse>>;

