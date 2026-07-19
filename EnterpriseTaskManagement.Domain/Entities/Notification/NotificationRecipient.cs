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

    private NotificationRecipient(
        Guid notificationId,
        Guid employeeId)
    {
        NotificationId = notificationId;

        EmployeeId = employeeId;

        DeliveredAt = DateTime.UtcNow;

        IsRead = false;

        IsArchived = false;

        IsDeleted = false;
    }

    /// <summary>
    /// Thông báo.
    /// </summary>
    public Guid NotificationId { get; private set; }
    public Notification Notification { get; private set; } = default!;
    /// <summary>
    /// Nhân viên nhận thông báo.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Thời điểm gửi đến người nhận.
    /// </summary>
    public DateTime DeliveredAt { get; private set; }

    /// <summary>
    /// Thời điểm đọc.
    /// </summary>
    public DateTime? ReadAt { get; private set; }

    /// <summary>
    /// Đã đọc.
    /// </summary>
    public bool IsRead { get; private set; }

    /// <summary>
    /// Lưu trữ thông báo.
    /// </summary>
    public bool IsArchived { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public static Result<NotificationRecipient> Create(
        Guid notificationId,
        Guid employeeId)
    {
        if (notificationId == Guid.Empty)
            return Result.Failure<NotificationRecipient>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<NotificationRecipient>(
                CommonErrors.Validation);

        return Result.Success(
            new NotificationRecipient(
                notificationId,
                employeeId));
    }

    /// <summary>
    /// Đánh dấu đã đọc.
    /// </summary>
    public Result MarkAsRead()
    {
        if (IsRead)
            return Result.Success();

        IsRead = true;

        ReadAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu chưa đọc.
    /// </summary>
    public Result MarkAsUnread()
    {
        IsRead = false;

        ReadAt = null;

        return Result.Success();
    }

    /// <summary>
    /// Lưu trữ thông báo.
    /// </summary>
    public Result Archive()
    {
        IsArchived = true;

        return Result.Success();
    }

    /// <summary>
    /// Bỏ lưu trữ.
    /// </summary>
    public Result Restore()
    {
        IsArchived = false;

        return Result.Success();
    }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }
}