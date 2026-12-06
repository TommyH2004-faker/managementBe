using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Abstractions.Auditing;

public interface IActivityTrail
{
    /// <summary>
    /// ID của bản ghi ActivityLog vừa được ghi gần nhất trong cùng scope (dùng làm khóa chu kỳ duyệt).
    /// </summary>
    Guid? LastRecordedActivityId => null;

    /// <summary>
    /// Chỉ Add ActivityLog vào DbContext, KHÔNG gọi SaveChanges.
    /// entityId = taskId cho mọi activity thuộc task (comment, checklist, label, assign, move...)
    /// để GetByTaskIdAsync hiển thị đúng.
    /// </summary>
    Task RecordAsync(
        ActivityType activityType,
        Guid entityId,
        string title,
        string? description = null,
        CancellationToken cancellationToken = default);
}