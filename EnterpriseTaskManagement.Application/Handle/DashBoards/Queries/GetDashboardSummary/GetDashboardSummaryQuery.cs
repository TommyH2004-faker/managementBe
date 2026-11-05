using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery
    : IRequest<Result<DashboardSummaryDto>>;