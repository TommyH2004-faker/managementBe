using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;

public sealed class GetSystemNotificationsQueryHandler
    : IRequestHandler<
        GetSystemNotificationsQuery,
        Result<SystemNotificationPage>>
{
    private const int MaxPageSize = 100;

    private readonly INotificationRepository _notifications;
    private readonly ICurrentUser _currentUser;

    public GetSystemNotificationsQueryHandler(
        INotificationRepository notifications,
        ICurrentUser currentUser)
    {
        _notifications = notifications;
        _currentUser = currentUser;
    }

    public async Task<Result<SystemNotificationPage>> Handle(
        GetSystemNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            return Result.Failure<SystemNotificationPage>(new Error(
                "Notification.SystemAdminRequired",
                "Chỉ Quản trị viên mới có quyền xem danh sách thông báo toàn hệ thống.",
                ErrorType.Forbidden));
        }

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
