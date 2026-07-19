using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;

public sealed class NotificationSetting : AuditableEntity
{
    private NotificationSetting()
    {
    }

    private NotificationSetting(Guid userId)
    {
        UserId = userId;

        EmailNotificationEnabled = true;

        PushNotificationEnabled = true;

        SmsNotificationEnabled = false;

        TaskReminderEnabled = true;

        ProjectNotificationEnabled = true;

        MentionNotificationEnabled = true;
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = default!;

    public bool EmailNotificationEnabled { get; private set; }

    public bool PushNotificationEnabled { get; private set; }

    public bool SmsNotificationEnabled { get; private set; }

    public bool TaskReminderEnabled { get; private set; }

    public bool ProjectNotificationEnabled { get; private set; }

    public bool MentionNotificationEnabled { get; private set; }

    public static NotificationSetting Create(Guid userId)
        => new(userId);

    public void Update(
        bool email,
        bool push,
        bool sms,
        bool reminder,
        bool project,
        bool mention)
    {
        EmailNotificationEnabled = email;
        PushNotificationEnabled = push;
        SmsNotificationEnabled = sms;
        TaskReminderEnabled = reminder;
        ProjectNotificationEnabled = project;
        MentionNotificationEnabled = mention;
    }
}