using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;

namespace EnterpriseTaskManagement.Domain.Services;

/// <summary>
/// Bảng ánh xạ tập trung duy nhất từ NotificationCode → 3 cờ cài đặt (Phương án A) trong NotificationSettings:
/// - ProjectNotificationEnabled: chỉ PROJECT_STATUS_CHANGED, PROJECT_UPDATED
/// - TaskReminderEnabled: TASK_DUE_SOON, TASK_OVERDUE, PROJECT_DUE_SOON, PROJECT_OVERDUE
/// - MentionNotificationEnabled: TASK_MENTIONED, TASK_REPLY_MENTIONED, CHAT_MENTIONED
/// Các thông báo quan trọng khác (giao/gỡ việc, duyệt/từ chối, thêm/gỡ thành viên dự án, import, checklist, attachment...) luôn gửi in-app.
/// </summary>
public static class NotificationSettingPolicy
{
    private static readonly HashSet<string> AlwaysSendInAppCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TASK_ASSIGNED",
        "TASK_UNASSIGNED",
        "TASK_APPROVED",
        "TASK_REJECTED",
        "TASK_SUBMITTED_FOR_REVIEW",
        "TASK_REOPENED",
        "TASK_IMPORTED",
        "PROJECT_MEMBER_ADDED",
        "PROJECT_MEMBER_REMOVED"
    };

    private static readonly HashSet<string> ProjectSettingCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PROJECT_STATUS_CHANGED",
        "PROJECT_UPDATED"
    };

    private static readonly HashSet<string> ReminderSettingCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TASK_DUE_SOON",
        "TASK_OVERDUE",
        "PROJECT_DUE_SOON",
        "PROJECT_OVERDUE"
    };

    private static readonly HashSet<string> MentionSettingCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TASK_MENTIONED",
        "TASK_REPLY_MENTIONED",
        "CHAT_MENTIONED"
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

            if (ProjectSettingCodes.Contains(code))
                return setting.ProjectNotificationEnabled;

            if (ReminderSettingCodes.Contains(code))
                return setting.TaskReminderEnabled;

            if (MentionSettingCodes.Contains(code) || code.EndsWith("_MENTIONED", StringComparison.Ordinal))
                return setting.MentionNotificationEnabled;

            return true;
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
