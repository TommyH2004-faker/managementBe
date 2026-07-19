using EnterpriseTaskManagement.Domain.Common.Entities;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Nhật ký thay đổi của Task.
/// </summary>
public sealed class TaskHistory : BaseEntity
{
    private TaskHistory()
    {
    }

    private TaskHistory(
        Guid taskId,
        TaskHistoryType historyType,
        string propertyName,
        string? oldValue,
        string? newValue,
        Guid changedBy)
    {
        TaskId = taskId;

        HistoryType = historyType;

        PropertyName = propertyName.Trim();

        OldValue = oldValue;

        NewValue = newValue;

        ChangedBy = changedBy;

        ChangedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Task.
    /// </summary>
    public Guid TaskId { get; private set; }

    /// <summary>
    /// Loại thay đổi.
    /// </summary>
    public TaskHistoryType HistoryType { get; private set; }

    /// <summary>
    /// Thuộc tính thay đổi.
    /// Ví dụ: Status, Priority...
    /// </summary>
    public string PropertyName { get; private set; } = default!;

    /// <summary>
    /// Giá trị cũ.
    /// </summary>
    public string? OldValue { get; private set; }

    /// <summary>
    /// Giá trị mới.
    /// </summary>
    public string? NewValue { get; private set; }

    /// <summary>
    /// Người thay đổi.
    /// </summary>
    public Guid ChangedBy { get; private set; }

    /// <summary>
    /// Thời điểm thay đổi.
    /// </summary>
    public DateTime ChangedAt { get; private set; }

    public static Result<TaskHistory> Create(
        Guid taskId,
        TaskHistoryType historyType,
        string propertyName,
        string? oldValue,
        string? newValue,
        Guid changedBy)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<TaskHistory>(
                CommonErrors.Validation);

        if (changedBy == Guid.Empty)
            return Result.Failure<TaskHistory>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(propertyName))
            return Result.Failure<TaskHistory>(
                CommonErrors.Validation);

        return Result.Success(
            new TaskHistory(
                taskId,
                historyType,
                propertyName,
                oldValue,
                newValue,
                changedBy));
    }
}