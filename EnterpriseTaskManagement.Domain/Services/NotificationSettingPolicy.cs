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
        "TASK_REVIEW_WITHDRAWN",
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

    /// <summary>
    /// Chỉ gửi Email tức thời (khi user không trực tuyến) cho các sự kiện quan trọng, tránh spam hộp thư với các thao tác nhỏ.
    /// </summary>
    private static readonly HashSet<string> InstantEmailCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TASK_ASSIGNED",
        "TASK_SUBMITTED_FOR_REVIEW",
        "TASK_APPROVED",
        "TASK_REJECTED",
        "TASK_REOPENED",
        "TASK_MENTIONED",
        "TASK_REPLY_MENTIONED",
        "PROJECT_MEMBER_ADDED",
        "TASK_DUE_SOON",
        "TASK_OVERDUE",
        "PROJECT_DUE_SOON",
        "PROJECT_OVERDUE"
    };

    private static readonly string[] NonDeliverableDomainSuffixes =
    {
        ".invalid",
        ".test",
        ".example",
        ".local"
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

    public static bool IsEmailEnabled(
        NotificationSetting? setting,
        string? notificationCode,
        NotificationType type)
    {
        if (setting is not null && !setting.EmailNotificationEnabled)
            return false;

        if (string.IsNullOrWhiteSpace(notificationCode))
            return false;

        var code = notificationCode.Trim().ToUpperInvariant();
        if (!InstantEmailCodes.Contains(code))
            return false;

        if (ReminderSettingCodes.Contains(code))
            return setting?.TaskReminderEnabled ?? true;

        if (MentionSettingCodes.Contains(code) || code.EndsWith("_MENTIONED", StringComparison.Ordinal))
            return setting?.MentionNotificationEnabled ?? true;

        if (ProjectSettingCodes.Contains(code))
            return setting?.ProjectNotificationEnabled ?? true;

        return true;
    }

    public static bool IsDeliverableExternalEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var trimmed = email.Trim();
        var atIndex = trimmed.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == trimmed.Length - 1)
            return false;

        var domain = trimmed[(atIndex + 1)..].ToLowerInvariant();
        if (domain == "localhost" || domain == "example.com" || domain == "example.org" || domain == "example.net")
            return false;

        foreach (var suffix in NonDeliverableDomainSuffixes)
        {
            if (domain.EndsWith(suffix, StringComparison.Ordinal))
                return false;
        }

        return domain.Contains('.', StringComparison.Ordinal);
    }
}
