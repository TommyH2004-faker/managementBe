
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Audit;

/// <summary>
/// Nhật ký hoạt động nghiệp vụ.
/// ActorUserId xác định tài khoản thực hiện.
/// EmployeeId liên kết hồ sơ nhân viên nếu có.
/// </summary>
public sealed class ActivityLog : BaseEntity
{
    private ActivityLog()
    {
    }

    private ActivityLog(
        Guid actorUserId,
        Guid? employeeId,
        ActivityType activityType,
        Guid entityId,
        string title,
        string description,
        Guid correlationId)
    {
        ActorUserId = actorUserId;
        EmployeeId = employeeId;
        ActivityType = activityType;
        EntityId = entityId;
        Title = title.Trim();
        Description = description.Trim();
        CorrelationId = correlationId;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// ID tài khoản thực hiện hành động.
    /// </summary>
    public Guid ActorUserId { get; private set; }

    /// <summary>
    /// ID hồ sơ nhân viên nếu tài khoản có hồ sơ.
    /// </summary>
    public Guid? EmployeeId { get; private set; }

    public ActivityType ActivityType { get; private set; }

    public Guid EntityId { get; private set; }

    public Guid CorrelationId { get; private set; }

    public string Title { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; }

    public static Result<ActivityLog> Create(
        Guid actorUserId,
        Guid? employeeId,
        ActivityType activityType,
        Guid entityId,
        string title,
        string description,
        Guid? correlationId = null)
    {
        if (actorUserId == Guid.Empty)
            return Result.Failure<ActivityLog>(
                CommonErrors.Validation);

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
                actorUserId,
                employeeId,
                activityType,
                entityId,
                title,
                description,
                correlationId ?? Guid.NewGuid()));
    }
}
