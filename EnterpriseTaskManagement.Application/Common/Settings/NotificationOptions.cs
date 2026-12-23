namespace EnterpriseTaskManagement.Application.Common.Settings;

public sealed class NotificationOptions
{
    public const string SectionName = "Notification";

    /// <summary>
    /// Múi giờ hiển thị trong nội dung thông báo (mặc định Asia/Ho_Chi_Minh). Dữ liệu lưu DB vẫn là UTC.
    /// </summary>
    public string DisplayTimeZone { get; set; } = "Asia/Ho_Chi_Minh";

    /// <summary>
    /// Bật/tắt gửi thông báo qua Email (qua OutboxProcessorService) cho các sự kiện quan trọng khi người dùng không trực tuyến.
    /// </summary>
    public bool EmailEnabled { get; set; } = true;
}

public static class NotificationTimeFormatter
{
    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        var requested = string.IsNullOrWhiteSpace(timeZoneId) ? "Asia/Ho_Chi_Minh" : timeZoneId.Trim();
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(requested);
        }
        catch (TimeZoneNotFoundException)
        {
            // Fallback trên Windows khi truyền IANA Asia/Ho_Chi_Minh
            if (string.Equals(requested, "Asia/Ho_Chi_Minh", StringComparison.OrdinalIgnoreCase))
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
                catch { /* fallback to +07 */ }
            }
            return TimeZoneInfo.CreateCustomTimeZone("ICT", TimeSpan.FromHours(7), "Indochina Time", "Indochina Time");
        }
    }

    public static string FormatDateTime(DateTime utcDateTime, string? timeZoneId)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    public static string FormatDate(DateTime? utcDateTime, string? timeZoneId)
    {
        if (!utcDateTime.HasValue)
            return "chưa đặt";

        var utc = utcDateTime.Value.Kind == DateTimeKind.Utc
            ? utcDateTime.Value
            : DateTime.SpecifyKind(utcDateTime.Value, DateTimeKind.Utc);
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return local.ToString("dd/MM/yyyy");
    }
}
