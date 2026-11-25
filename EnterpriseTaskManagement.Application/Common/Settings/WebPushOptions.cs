namespace EnterpriseTaskManagement.Application.Common.Settings;

public sealed class WebPushOptions
{
    public const string SectionName = "WebPush";

    /// <summary>Công tắc bật/tắt Web Push toàn hệ thống (S12: mặc định false).</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>VAPID Public Key (Base64URL). Đọc từ cấu hình/secret, không hard-code.</summary>
    public string PublicKey { get; set; } = string.Empty;

    /// <summary>VAPID Private Key (Base64URL). Đọc từ biến môi trường/User Secrets, không commit khóa thật.</summary>
    public string PrivateKey { get; set; } = string.Empty;

    /// <summary>VAPID Subject (mailto:admin@example.com hoặc URL HTTPS).</summary>
    public string Subject { get; set; } = "mailto:admin@enterprisetask.local";

    /// <summary>Số lần lỗi tạm thời tối đa trước khi tự vô hiệu hóa subscription.</summary>
    public int MaxFailureCount { get; set; } = 5;

    /// <summary>Danh sách NotificationCode được phép gửi Web Push.</summary>
    public List<string> ImportantCodes { get; set; } = new()
    {
        "TASK_ASSIGNED",
        "TASK_UNASSIGNED",
        "TASK_APPROVED",
        "TASK_REJECTED",
        "TASK_MENTIONED",
        "TASK_DUE_SOON",
        "TASK_OVERDUE",
        "PROJECT_MEMBER_ADDED",
        "PROJECT_MEMBER_REMOVED",
        "PROJECT_UPDATED"
    };

    public bool IsConfigured =>
        Enabled &&
        !string.IsNullOrWhiteSpace(PublicKey) &&
        !string.IsNullOrWhiteSpace(PrivateKey) &&
        !string.IsNullOrWhiteSpace(Subject);
}
