using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.Notification;

/// <summary>
/// Người nhận thông báo.
/// </summary>
public sealed class NotificationRecipient : BaseEntity
{
    private NotificationRecipient()
    {
    }

    private NotificationRecipient(Guid notificationId, Guid userId)
    {
        NotificationId = notificationId;
        UserId = userId;
        DeliveredAt = DateTime.UtcNow;
        IsRead = false;
        IsArchived = false;
        IsDeleted = false;
    }

    public Guid NotificationId { get; private set; }
    public Notification Notification { get; private set; } = default!;

    /// <summary>
    /// Tài khoản đăng nhập nhận thông báo (Users.Id), không phải EmployeeProfile.Id.
    /// </summary>
    public Guid UserId { get; private set; }

    public DateTime DeliveredAt { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public bool IsRead { get; private set; }
    public bool IsArchived { get; private set; }
    public bool IsDeleted { get; private set; }

    public static Result<NotificationRecipient> Create(Guid notificationId, Guid userId)
    {
        if (notificationId == Guid.Empty)
            return Result.Failure<NotificationRecipient>(CommonErrors.Validation);

        if (userId == Guid.Empty)
            return Result.Failure<NotificationRecipient>(CommonErrors.Validation);

        return Result.Success(new NotificationRecipient(notificationId, userId));
    }

    public Result MarkAsRead()
    {
        if (IsRead)
            return Result.Success();

        IsRead = true;
        ReadAt = DateTime.UtcNow;
        return Result.Success();
    }

    public Result MarkAsUnread()
    {
        IsRead = false;
        ReadAt = null;
        return Result.Success();
    }

    public Result Archive()
    {
        IsArchived = true;
        return Result.Success();
    }

    public Result Restore()
    {
        IsArchived = false;
        return Result.Success();
    }

    public Result Delete()
    {
        IsDeleted = true;
        return Result.Success();
    }
}