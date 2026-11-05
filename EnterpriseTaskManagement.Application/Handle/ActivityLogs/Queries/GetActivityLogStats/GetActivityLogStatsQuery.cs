using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogStats;

public sealed record GetActivityLogStatsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null)
    : IRequest<Result<ActivityLogStatsDto>>;