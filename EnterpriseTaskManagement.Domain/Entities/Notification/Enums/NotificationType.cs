namespace EnterpriseTaskManagement.Domain.Entities.Notification.Enums;

/// <summary>
/// Loại thông báo.
/// </summary>
public enum NotificationType
{
    System = 1,

    Project = 2,

    Task = 3,

    Comment = 4,

    Mention = 5,

    Message = 6,

    Deadline = 7,

    Assignment = 8,

    Approval = 9
}