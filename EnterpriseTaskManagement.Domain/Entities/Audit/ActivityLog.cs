using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Audit.Enums;


namespace EnterpriseTaskManagement.Domain.Entities.Audit;

/// <summary>
/// Nhật ký hoạt động nghiệp vụ.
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
        string action,
        string description)
    {
        EmployeeId = employeeId;

        ActivityType = activityType;

        EntityId = entityId;

        Action = action.Trim();

        Description = description.Trim();

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Người thực hiện.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Loại hoạt động.
    /// </summary>
    public ActivityType ActivityType { get; private set; }
    /// <summary>
    /// Dùng để liên kết các log cùng một transaction.
    /// </summary>
    public Guid CorrelationId { get; private set; }
    /// <summary>
    /// Entity được tác động.
    /// </summary>
    public Guid EntityId { get; private set; }

    /// <summary>
    /// Hành động.
    /// </summary>
    public string Action { get; private set; } = default!;

    /// <summary>
    /// Mô tả.
    /// </summary>
    public string Description { get; private set; } = default!;

    /// <summary>
    /// Thời điểm thực hiện.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    public static Result<ActivityLog> Create(
        Guid employeeId,
        ActivityType activityType,
        Guid entityId,
        string action,
        string description)
    {
        if (employeeId == Guid.Empty)
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        if (entityId == Guid.Empty)
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(action))
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

        return Result.Success(
            new ActivityLog(
                employeeId,
                activityType,
                entityId,
                action,
                description));
    }
}