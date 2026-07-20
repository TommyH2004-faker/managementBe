using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement;

/// <summary>
/// Mục công việc trong Checklist.
/// </summary>
public sealed class ChecklistItem : BaseEntity
{
    private ChecklistItem()
    {
    }

    private ChecklistItem(
        Guid checklistId,
        string content,
        int orderIndex)
    {
        ChecklistId = checklistId;

        Content = content.Trim();

        OrderIndex = orderIndex;

        IsCompleted = false;

        IsDeleted = false;
    }

    /// <summary>
    /// Checklist sở hữu Item.
    /// </summary>
    public Guid ChecklistId { get; private set; }
    public Checklist Checklist { get; private set; } = default!;

    /// <summary>
    /// Nội dung công việc.
    /// </summary>
    public string Content { get; private set; } = default!;

    /// <summary>
    /// Thứ tự hiển thị.
    /// </summary>
    public int OrderIndex { get; private set; }

    /// <summary>
    /// Đã hoàn thành hay chưa.
    /// </summary>
    public bool IsCompleted { get; private set; }

    /// <summary>
    /// Thời điểm hoàn thành.
    /// </summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>
    /// Xóa mềm.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public static Result<ChecklistItem> Create(
        Guid checklistId,
        string content,
        int orderIndex)
    {
        if (checklistId == Guid.Empty)
            return Result.Failure<ChecklistItem>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure<ChecklistItem>(
                CommonErrors.Validation);

        if (orderIndex < 0)
            return Result.Failure<ChecklistItem>(
                CommonErrors.Validation);

        return Result.Success(
            new ChecklistItem(
                checklistId,
                content,
                orderIndex));
    }

    /// <summary>
    /// Cập nhật nội dung.
    /// </summary>
    public Result UpdateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result.Failure(
                CommonErrors.Validation);

        Content = content.Trim();

        return Result.Success();
    }

    /// <summary>
    /// Thay đổi vị trí hiển thị.
    /// </summary>
    public Result ChangeOrder(int orderIndex)
    {
        if (orderIndex < 0)
            return Result.Failure(
                CommonErrors.Validation);

        OrderIndex = orderIndex;

        return Result.Success();
    }

    /// <summary>
    /// Đánh dấu hoàn thành.
    /// </summary>
    public Result Complete()
    {
        IsCompleted = true;

        CompletedAt = DateTime.UtcNow;

        return Result.Success();
    }

    /// <summary>
    /// Mở lại Item.
    /// </summary>
    public Result Reopen()
    {
        IsCompleted = false;

        CompletedAt = null;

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