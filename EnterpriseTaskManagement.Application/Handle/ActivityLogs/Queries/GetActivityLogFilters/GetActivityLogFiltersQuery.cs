using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogFilters;

public sealed record GetActivityLogFiltersQuery
    : IRequest<Result<ActivityLogFilterOptionsDto>>;