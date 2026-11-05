
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;

public sealed class GetSystemNotificationsQueryHandler
    : IRequestHandler<
        GetSystemNotificationsQuery,
        Result<SystemNotificationPage>>
{
    private const int MaxPageSize = 100;

    private readonly INotificationRepository _notifications;

    public GetSystemNotificationsQueryHandler(
        INotificationRepository notifications)
    {
        _notifications = notifications;
    }

    public async Task<Result<SystemNotificationPage>> Handle(
        GetSystemNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var kind = string.Equals(
            request.Kind?.Trim(),
            "mention",
            StringComparison.OrdinalIgnoreCase)
                ? "mention"
                : "general";

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var result = await _notifications.GetSystemPageAsync(
            kind,
            page,
            pageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
