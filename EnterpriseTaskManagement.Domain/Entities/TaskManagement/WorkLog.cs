using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Nhật ký thời gian làm việc trên Task.
/// </summary>
public sealed class WorkLog : BaseEntity
{
    private WorkLog()
    {
    }

    private WorkLog(
        Guid taskId,
        Guid employeeId,
        DateTime startTime,
        DateTime endTime,
        string description)
    {
        TaskId = taskId;

        EmployeeId = employeeId;

        StartTime = startTime;

        EndTime = endTime;

        Description = description.Trim();

        Hours = Math.Round((decimal)(endTime - startTime).TotalHours, 2);

        CreatedAt = DateTime.UtcNow;

        IsDeleted = false;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Nhân viên ghi nhận thời gian.
    /// </summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>
    /// Thời gian bắt đầu.
    /// </summary>
    public DateTime StartTime { get; private set; }

    /// <summary>
    /// Thời gian kết thúc.
    /// </summary>
    public DateTime EndTime { get; private set; }

    /// <summary>
    /// Tổng số giờ làm.
    /// </summary>
    public decimal Hours { get; private set; }

    /// <summary>
    /// Nội dung công việc.
    /// </summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    /// Thời điểm tạo.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public static Result<WorkLog> Create(
        Guid taskId,
        Guid employeeId,
        DateTime startTime,
        DateTime endTime,
        string description)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<WorkLog>(
                CommonErrors.Validation);

        if (employeeId == Guid.Empty)
            return Result.Failure<WorkLog>(
                CommonErrors.Validation);

        if (endTime <= startTime)
            return Result.Failure<WorkLog>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<WorkLog>(
                CommonErrors.Validation);

        return Result.Success(
            new WorkLog(
                taskId,
                employeeId,
                startTime,
                endTime,
                description));
    }

    /// <summary>
    /// Cập nhật thời gian làm việc.
    /// </summary>
    public Result UpdateTime(
        DateTime startTime,
        DateTime endTime)
    {
        if (endTime <= startTime)
            return Result.Failure(
                CommonErrors.Validation);

        StartTime = startTime;

        EndTime = endTime;

        Hours = Math.Round(
            (decimal)(endTime - startTime).TotalHours,
            2);

        return Result.Success();
    }

    /// <summary>
    /// Cập nhật mô tả.
    /// </summary>
    public Result UpdateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure(
                CommonErrors.Validation);

        Description = description.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục.
    /// </summary>
    public Result Restore()
    {
        IsDeleted = false;

        return Result.Success();
    }
}