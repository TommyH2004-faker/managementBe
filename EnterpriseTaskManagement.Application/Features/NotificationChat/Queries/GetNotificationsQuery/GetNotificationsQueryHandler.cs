using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetNotificationsQuery;

public sealed class GetNotificationsQueryHandler
    : IRequestHandler<GetNotificationsQuery, Result<NotificationPage>>
{
    private const int MaxPageSize = 50;

    private readonly INotificationRepository _notifications;
    private readonly ICurrentUser _currentUser;

    public GetNotificationsQueryHandler(
        INotificationRepository notifications,
        ICurrentUser currentUser)
    {
        _notifications = notifications;
        _currentUser = currentUser;
    }

    public async Task<Result<NotificationPage>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Result.Failure<NotificationPage>(CommonErrors.Validation);

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var result = await _notifications.GetPageAsync(
            userId,
            request.Kind,
            page,
            pageSize,
            cancellationToken);

        return Result.Success(result);
    }
}