using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<Result<DashboardSummaryDto>>;