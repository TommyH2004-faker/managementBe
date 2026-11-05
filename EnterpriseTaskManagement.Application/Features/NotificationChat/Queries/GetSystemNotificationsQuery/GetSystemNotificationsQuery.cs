
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;

public sealed record GetSystemNotificationsQuery(
    string? Kind,
    int Page,
    int PageSize)
    : IRequest<Result<SystemNotificationPage>>;
