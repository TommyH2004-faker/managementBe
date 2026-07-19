using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Hoạt động của Task dùng để hiển thị Timeline.
/// </summary>
public sealed class TaskActivity : BaseEntity
{
    private TaskActivity()
    {
    }

    private TaskActivity(
        Guid taskId,
        Guid employeeId,
        TaskActivityType activityType,
        string description)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        ActivityType = activityType;

        Description = description.Trim();

        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Người thực hiện.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Loại hoạt động.
    /// </summary>
    public TaskActivityType ActivityType { get; private set; }

    /// <summary>
    /// Nội dung hiển thị Timeline.
    /// </summary>
    public string Description { get; private set; } = default!;

    /// <summary>
    /// Thời điểm diễn ra.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    public static Result<TaskActivity> Create(
        Guid taskId,
        Guid employeeId,
        TaskActivityType activityType,
        string description)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskActivity>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<TaskActivity>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<TaskActivity>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskActivity(
                taskId,
                employeeId,
                activityType,
                description));
    }

    /// <summary>
    /// Cập nhật nội dung hiển thị.
    /// </summary>
    public Result UpdateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                CommonErrors.Validation);

        Description = description.Trim();

        return Result.Success();
    }
}