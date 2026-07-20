
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Checklist của một Task.
/// </summary>
public sealed class Checklist : BaseEntity
{
    private Checklist()
    {
    }

    private Checklist(
        Guid taskId,
        string title)
    {
        TaskId = taskId;

        Title = title.Trim();

        IsCompleted = false;

        IsDeleted = false;
    }

    /// <summary>
    /// Task sở hữu Checklist.
    /// </summary>
    public Guid TaskId { get; private set; }
    /// <summary>
    /// Task sở hữu Checklist.
    /// </summary>
    public TaskItem Task { get; private set; } = default!;
    /// <summary>
    /// Tiêu đề Checklist.
    /// </summary>
    public string Title { get; private set; } = default!;

    /// <summary>
    /// Đã hoàn thành hay chưa.
    /// </summary>
    public bool IsCompleted { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }
    private readonly List<ChecklistItem> _items = new();

    public IReadOnlyCollection<ChecklistItem> Items
        => _items.AsReadOnly();


    public static Result<Checklist> Create(
        Guid taskId,
        string title)
    {
        if (taskId == Guid.Empty)
            return Result.Failure<Checklist>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<Checklist>(
                CommonErrors.Validation);

        return Result.Success(
            new Checklist(
                taskId,
                title));
    }

    /// <summary>
    /// Đổi tên Checklist.
    /// </summary>
    public Result Rename(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure(
                CommonErrors.Validation);

        Title = title.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu hoàn thành.
    /// </summary>
    public Result Complete()
    {
        IsCompleted = true;

        return Result.Success();
    }

    /// <summary>
    /// Mở lại Checklist.
    /// </summary>
    public Result Reopen()
    {
        IsCompleted = false;

        return Result.Success();
    }

    /// <summary>
    /// Xóa mềm Checklist.
    /// </summary>
    public Result Delete()
    {
        IsDeleted = true;

        return Result.Success();
    }

    /// <summary>
    /// Khôi phục Checklist.
    /// </summary>
    public Result Restore()
    {
        IsDeleted = false;

        return Result.Success();
    }
}