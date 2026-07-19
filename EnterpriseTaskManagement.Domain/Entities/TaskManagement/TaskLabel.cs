using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Liên kết giữa Task và Label.
/// </summary>
public sealed class TaskLabel : BaseEntity
{
    private TaskLabel()
    {
    }

    private TaskLabel(
        Guid taskId,
        Guid labelId)
    {
        TaskId = taskId;

        LabelId = labelId;

        AssignedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Label.
    /// </summary>
    public Guid LabelId { get; private set; }

    /// <summary>
    /// Thời điểm gán Label.
    /// </summary>
    public DateTime AssignedAt { get; private set; }

    /// <summary>
    /// Đang sử dụng.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<TaskLabel> Create(
        Guid taskId,
        Guid labelId)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskLabel>(
                CommonErrors.Validation);

        if (labelId == Guid.Empty)
            return Result.Failure<TaskLabel>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskLabel(
                taskId,
                labelId));
    }

    /// <summary>
    /// Gỡ Label khỏi Task.
    /// </summary>
    public Result Remove()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Gán lại Label.
    /// </summary>
    public Result Restore()
    {
        IsActive = true;

        AssignedAt = DateTime.UtcNow;

        return Result.Success();
    }
}