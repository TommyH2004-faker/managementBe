using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;

namespace EnterpriseTaskManagement.Domain.Services;

/// <summary>
/// Bảng ánh xạ tập trung duy nhất từ NotificationCode → cờ cài đặt trong NotificationSettings.
/// Các mã thuộc nhóm quan trọng bắt buộc luôn gửi in-app bất kể cài đặt người dùng.
/// </summary>
public static class NotificationSettingPolicy
{
    private static readonly HashSet<string> AlwaysSendInAppCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TASK_ASSIGNED",
        "TASK_UNASSIGNED",
        "TASK_APPROVED",
        "TASK_REJECTED",
        "TASK_IMPORTED"
    };

    public static bool IsAlwaysSendInApp(string? notificationCode)
        => !string.IsNullOrWhiteSpace(notificationCode) && AlwaysSendInAppCodes.Contains(notificationCode.Trim());

    public static bool IsInAppEnabled(
        NotificationSetting? setting,
        string? notificationCode,
        NotificationType type)
    {
        // Nhóm quan trọng luôn gửi in-app
        if (IsAlwaysSendInApp(notificationCode))
            return true;

        if (setting is null)
            return true;

        if (!string.IsNullOrWhiteSpace(notificationCode))
        {
            var code = notificationCode.Trim().ToUpperInvariant();

            if (code.StartsWith("PROJECT_", StringComparison.Ordinal))
                return setting.ProjectNotificationEnabled;

            if (code is "TASK_DUE_SOON" or "TASK_OVERDUE")
                return setting.TaskReminderEnabled;

            if (code.EndsWith("_MENTIONED", StringComparison.Ordinal) || code == "TASK_MENTIONED")
                return setting.MentionNotificationEnabled;
        }

        return type switch
        {
            NotificationType.Project  => setting.ProjectNotificationEnabled,
            NotificationType.Mention  => setting.MentionNotificationEnabled,
            NotificationType.Deadline => setting.TaskReminderEnabled,
            _ => true
        };
    }
}
