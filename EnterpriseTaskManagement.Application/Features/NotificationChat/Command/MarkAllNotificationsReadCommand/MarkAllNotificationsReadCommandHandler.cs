using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkAllNotificationsReadCommand;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Notifications;


public sealed class MarkAllNotificationsReadCommandHandler
    : IRequestHandler<MarkAllNotificationsReadCommand, Result>
{
    private readonly INotificationRepository _notifications;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public MarkAllNotificationsReadCommandHandler(
        INotificationRepository notifications,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _notifications = notifications;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MarkAllNotificationsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var recipients = await _notifications.GetUnreadRecipientsForUpdateAsync(
            userId,
            notificationId: null,
            request.Kind,
            cancellationToken);

        if (recipients.Count == 0)
            return Result.Success();

        foreach (var recipient in recipients)
            recipient.MarkAsRead();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}