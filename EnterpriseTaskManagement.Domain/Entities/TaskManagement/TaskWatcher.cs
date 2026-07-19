using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Người theo dõi Task.
/// Người theo dõi sẽ nhận thông báo khi Task có thay đổi,
/// nhưng không nhất thiết là người thực hiện Task.
/// </summary>
public sealed class TaskWatcher : BaseEntity
{
    private TaskWatcher()
    {
    }

    private TaskWatcher(
        Guid taskId,
        Guid employeeId,
        Guid addedBy)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        AddedBy = addedBy;

        AddedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Nhân viên theo dõi.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Người thêm Watcher.
    /// </summary>
    public Guid AddedBy { get; private set; }

    /// <summary>
    /// Thời điểm thêm.
    /// </summary>
    public DateTime AddedAt { get; private set; }

    /// <summary>
    /// Đang theo dõi.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<TaskWatcher> Create(
        Guid taskId,
        Guid employeeId,
        Guid addedBy)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskWatcher>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<TaskWatcher>(
                CommonErrors.Validation);

        if (addedBy == Guid.Empty)
            return Result.Failure<TaskWatcher>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskWatcher(
                taskId,
                employeeId,
                addedBy));
    }

    /// <summary>
    /// Bắt đầu theo dõi lại Task.
    /// </summary>
    public Result Watch()
    {
        IsActive = true;

        return Result.Success();
    }

    /// <summary>
    /// Ngừng theo dõi Task.
    /// </summary>
    public Result Unwatch()
    {
        IsActive = false;

        return Result.Success();
    }
}