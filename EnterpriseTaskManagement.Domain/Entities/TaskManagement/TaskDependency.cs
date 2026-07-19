using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Quan hệ phụ thuộc giữa hai Task.
/// </summary>
public sealed class TaskDependency : BaseEntity
{
    private TaskDependency()
    {
    }

    private TaskDependency(
        Guid predecessorTaskId,
        Guid successorTaskId,
        DependencyType dependencyType,
        Guid createdBy)
    {
        PredecessorTaskId = predecessorTaskId;

        SuccessorTaskId = successorTaskId;

        DependencyType = dependencyType;

        CreatedBy = createdBy;

        CreatedAt = DateTime.UtcNow;

        IsActive = true;
    }

    /// <summary>
    /// Task tiền nhiệm.
    /// </summary>
    public Guid PredecessorTaskId { get; private set; }

    /// <summary>
    /// Task kế nhiệm.
    /// </summary>
    public Guid SuccessorTaskId { get; private set; }

    /// <summary>
    /// Loại phụ thuộc.
    /// </summary>
    public DependencyType DependencyType { get; private set; }

    /// <summary>
    /// Người tạo.
    /// </summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>
    /// Thời điểm tạo.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Đang có hiệu lực.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<TaskDependency> Create(
        Guid predecessorTaskId,
        Guid successorTaskId,
        DependencyType dependencyType,
        Guid createdBy)
    {
        if (predecessorTaskId == Guid.Empty)
            return Result.Failure<TaskDependency>(
                CommonErrors.Validation);

        if (successorTaskId == Guid.Empty)
            return Result.Failure<TaskDependency>(
                CommonErrors.Validation);

        if (createdBy == Guid.Empty)
            return Result.Failure<TaskDependency>(
                CommonErrors.Validation);

        if (predecessorTaskId == successorTaskId)
            return Result.Failure<TaskDependency>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskDependency(
                predecessorTaskId,
                successorTaskId,
                dependencyType,
                createdBy));
    }

    /// <summary>
    /// Thay đổi loại phụ thuộc.
    /// </summary>
    public Result ChangeDependencyType(
        DependencyType dependencyType)
    {
        DependencyType = dependencyType;

        return Result.Success();
    }

    /// <summary>
    /// Hủy quan hệ phụ thuộc.
    /// </summary>
    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục quan hệ phụ thuộc.
    /// </summary>
    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }
}