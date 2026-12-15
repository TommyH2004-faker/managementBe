using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Phân công nhân viên thực hiện Task.
/// </summary>
public sealed class TaskAssignment : BaseEntity
{
    private TaskAssignment()
    {
    }

    private TaskAssignment(
        Guid taskId,
        Guid employeeId,
        Guid assignedBy)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        AssignedBy = assignedBy;

        AssignedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Nhân viên được giao.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Người giao việc.
    /// </summary>
    public Guid AssignedBy { get; private set; }

    /// <summary>
    /// Thời điểm giao.
    /// </summary>
    public DateTime AssignedAt { get; private set; }

    /// <summary>
    /// Thời điểm hủy phân công.
    /// </summary>
    public DateTime? UnassignedAt { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<TaskAssignment> Create(
        Guid taskId,
        Guid employeeId,
        Guid assignedBy)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskAssignment>(CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<TaskAssignment>(CommonErrors.Validation);

        if (assignedBy == Guid.Empty)
            return Result.Failure<TaskAssignment>(CommonErrors.Validation);

        return Result.Success(
            new TaskAssignment(
                taskId,
                employeeId,
                assignedBy));
    }

    public Result Remove()
    {
        IsActive = false;

        UnassignedAt = DateTime.UtcNow;

        return Result.Success();
    }

    public Result Restore(Guid? assignedBy = null)
    {
        IsActive = true;

        if (assignedBy.HasValue && assignedBy.Value != Guid.Empty)
        {
            AssignedBy = assignedBy.Value;
            AssignedAt = DateTime.UtcNow;
        }

        UnassignedAt = null;

        return Result.Success();
    }
}