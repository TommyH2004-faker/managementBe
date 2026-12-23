using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;
using ProjectStatusEnum = EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum.ProjectStatus;

namespace EnterpriseTaskManagement.Domain.Common;

/// <summary>
/// Chuẩn hóa mốc ngày hiện tại theo múi giờ Việt Nam (UTC+7, không có DST)
/// để xác định trạng thái quá hạn thống nhất trên toàn bộ hệ thống.
/// Quy tắc: chỉ tính quá hạn từ ngày hôm sau của hạn (date-only theo giờ Việt Nam)
/// và khi đối tượng chưa hoàn thành.
/// </summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    /// <summary>
    /// Trả về đầu ngày (00:00:00) của hôm nay theo lịch Việt Nam (UTC+7),
    /// gắn DateTimeKind.Utc để so sánh trực tiếp với cột ngày lưu dạng YYYY-MM-DDT00:00:00Z trong PostgreSQL.
    /// Ví dụ: 2026-12-23 19:00 UTC (= 2026-12-24 02:00 VN) => 2026-12-24T00:00:00Z.
    /// </summary>
    public static DateTime GetTodayUtc(DateTime? utcNow = null)
    {
        var nowUtc = utcNow ?? DateTime.UtcNow;
        var vnDate = nowUtc.Add(Offset).Date;
        return DateTime.SpecifyKind(vnDate, DateTimeKind.Utc);
    }

    /// <summary>
    /// Lấy phần ngày (YYYY-MM-DD, Kind=Utc) từ một mốc hạn (DueDate / EndDate).
    /// </summary>
    public static DateTime NormalizeDateOnlyUtc(DateTime value)
    {
        return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
    }

    /// <summary>
    /// Kiểm tra một mốc hạn (date-only) đã bước sang ngày hôm sau theo giờ Việt Nam hay chưa.
    /// </summary>
    public static bool IsDateOverdue(DateTime? dueDate, DateTime? utcNow = null)
    {
        if (!dueDate.HasValue)
            return false;

        return dueDate.Value.Date < GetTodayUtc(utcNow).Date;
    }

    /// <summary>
    /// Kiểm tra công việc có quá hạn hay không:
    /// chưa Done và DueDate &lt; hôm nay (giờ Việt Nam).
    /// </summary>
    public static bool IsTaskOverdue(DateTime? dueDate, TaskStatusEnum status, DateTime? utcNow = null)
    {
        if (status == TaskStatusEnum.Done)
            return false;

        return IsDateOverdue(dueDate, utcNow);
    }

    /// <summary>
    /// Số ngày quá hạn của công việc (0 nếu chưa quá hạn hoặc đã Done).
    /// </summary>
    public static int GetTaskOverdueDays(DateTime? dueDate, TaskStatusEnum status, DateTime? utcNow = null)
    {
        if (!IsTaskOverdue(dueDate, status, utcNow))
            return 0;

        return Math.Max(1, (GetTodayUtc(utcNow).Date - dueDate!.Value.Date).Days);
    }

    /// <summary>
    /// Kiểm tra dự án có quá hạn hay không:
    /// chỉ tính cho dự án đang ở trạng thái Planning hoặc Active và EndDate &lt; hôm nay (giờ Việt Nam).
    /// </summary>
    public static bool IsProjectOverdue(DateTime? endDate, ProjectStatusEnum status, DateTime? utcNow = null)
    {
        if (status is not (ProjectStatusEnum.Planning or ProjectStatusEnum.Active))
            return false;

        return IsDateOverdue(endDate, utcNow);
    }

    /// <summary>
    /// Số ngày quá hạn của dự án (0 nếu chưa quá hạn hoặc đã kết thúc/tạm dừng).
    /// </summary>
    public static int GetProjectOverdueDays(DateTime? endDate, ProjectStatusEnum status, DateTime? utcNow = null)
    {
        if (!IsProjectOverdue(endDate, status, utcNow))
            return 0;

        return Math.Max(1, (GetTodayUtc(utcNow).Date - endDate!.Value.Date).Days);
    }
}
