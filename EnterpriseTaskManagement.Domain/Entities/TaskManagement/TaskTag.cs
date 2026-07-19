using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Liên kết giữa Task và Tag.
/// </summary>
public sealed class TaskTag : BaseEntity
{
    private TaskTag()
    {
    }

    private TaskTag(
        Guid taskId,
        Guid tagId)
    {
        TaskId = taskId;

        TagId = tagId;

        AssignedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Tag.
    /// </summary>
    public Guid TagId { get; private set; }

    /// <summary>
    /// Thời điểm gắn Tag.
    /// </summary>
    public DateTime AssignedAt { get; private set; }

    /// <summary>
    /// Đang được sử dụng.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<TaskTag> Create(
        Guid taskId,
        Guid tagId)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskTag>(
                CommonErrors.Validation);

        if (tagId == Guid.Empty)
            return Result.Failure<TaskTag>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskTag(
                taskId,
                tagId));
    }

    /// <summary>
    /// Gỡ Tag khỏi Task.
    /// </summary>
    public Result Remove()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Gắn lại Tag.
    /// </summary>
    public Result Restore()
    {
        IsActive = true;

        AssignedAt = DateTime.UtcNow;

        return Result.Success();
    }
}