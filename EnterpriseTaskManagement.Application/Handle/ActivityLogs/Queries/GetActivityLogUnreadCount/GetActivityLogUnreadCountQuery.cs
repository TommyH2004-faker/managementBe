using EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.Queries.GetActivityLogUnreadCount;

public sealed record GetActivityLogUnreadCountQuery(
    DateTime? Since = null)
    : IRequest<Result<ActivityLogUnreadCountDto>>;
