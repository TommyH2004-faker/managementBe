using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkNotificationReadCommand;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Notifications;


public sealed class MarkNotificationReadCommandHandler
    : IRequestHandler<MarkNotificationReadCommand, Result>
{
    private readonly INotificationRepository _notifications;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public MarkNotificationReadCommandHandler(
        INotificationRepository notifications,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _notifications = notifications;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MarkNotificationReadCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        if (request.NotificationId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        // Chỉ lấy recipient chưa đọc thuộc đúng người dùng hiện tại.
        // Rỗng nghĩa là đã đọc rồi hoặc không phải của họ: coi là thành công (idempotent).
        var recipients = await _notifications.GetUnreadRecipientsForUpdateAsync(
            userId,
            request.NotificationId,
            kind: null,
            cancellationToken);

        if (recipients.Count == 0)
            return Result.Success();

        foreach (var recipient in recipients)
            recipient.MarkAsRead();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}