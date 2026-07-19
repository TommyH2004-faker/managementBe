using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Audit;

/// <summary>
/// Nhật ký hoạt động nghiệp vụ hiển thị cho người dùng.
/// Ví dụ:
/// - Nguyễn Văn A tạo Project ERP
/// - Trần Văn B giao Task Login
/// - Lê Văn C bình luận Task
/// </summary>
public sealed class ActivityLog : BaseEntity
{
    private ActivityLog()
    {
    }

    private ActivityLog(
        Guid employeeId,
        ActivityType activityType,
        Guid entityId,
        string title,
        string description,
        Guid correlationId)
    {
        EmployeeId = employeeId;

        ActivityType = activityType;

        EntityId = entityId;

        Title = title.Trim();

        Description = description.Trim();

        CorrelationId = correlationId;

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Người thực hiện.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Module nghiệp vụ.
    /// </summary>
    public ActivityType ActivityType { get; private set; }

    /// <summary>
    /// Entity liên quan.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Gom nhiều log cùng transaction.
    /// </summary>
    public Guid CorrelationId { get; private set; }

    /// <summary>
    /// Tiêu đề ngắn.
    /// Ví dụ:
    /// Created Project
    /// Assigned Task
    /// Added Member
    /// </summary>
    public string Title { get; private set; } = default!;

    /// <summary>
    /// Nội dung hiển thị.
    /// </summary>
    public string Description { get; private set; } = default!;

    /// <summary>
    /// Thời điểm tạo.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    public static Result<ActivityLog> Create(
        Guid employeeId,
        ActivityType activityType,
        Guid entityId,
        string title,
        string description,
        Guid? correlationId = null)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        if (entityId == Guid.Empty)
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        return Result.Success(
            new ActivityLog(
                employeeId,
                activityType,
                entityId,
                title,
                description,
                correlationId ?? Guid.NewGuid()));
    }
}