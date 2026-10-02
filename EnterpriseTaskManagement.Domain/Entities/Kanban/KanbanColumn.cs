using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Kanban;

/// <summary>
/// Cột trong Kanban Board.
/// </summary>
public sealed class KanbanColumn : BaseEntity
{
    private KanbanColumn()
    {
    }
 
    private KanbanColumn(
        Guid boardId,
        string name,
        ColumnType columnType,
        int orderIndex)
    {
        BoardId = boardId;
        Name = name.Trim();
        ColumnType = columnType;
        OrderIndex = orderIndex;

        WipLimit = 0;
        Color = "#6c757d";

        IsCompletedColumn = columnType == ColumnType.Done;
        IsActive = true;
    }

    /// <summary>
    /// Board sở hữu column.
    /// </summary>
    public Guid BoardId { get; private set; }

    /// <summary>
    /// Board.
    /// </summary>
    public KanbanBoard Board { get; private set; } = default!;

    /// <summary>
    /// Tên column.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Loại column.
    /// </summary>
    public ColumnType ColumnType { get; private set; }

    /// <summary>
    /// Thứ tự hiển thị.
    /// </summary>
    public int OrderIndex { get; private set; }

    /// <summary>
    /// Giới hạn số task.
    /// 0 = không giới hạn.
    /// </summary>
    public int WipLimit { get; private set; }

    /// <summary>
    /// Màu hiển thị.
    /// </summary>
    public string Color { get; private set; } = "#6c757d";

    /// <summary>
    /// Có phải column hoàn thành hay không.
    /// </summary>
    public bool IsCompletedColumn { get; private set; }

    /// <summary>
    /// Column đang hoạt động.
    /// </summary>
    public bool IsActive { get; private set; }

    public static Result<KanbanColumn> Create(
        Guid boardId,
        string name,
        ColumnType columnType,
        int orderIndex)
    {
        if (boardId == Guid.Empty)
        {
            return Result.Failure<KanbanColumn>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<KanbanColumn>(
                CommonErrors.Validation);
        }

        if (orderIndex < 0)
        {
            return Result.Failure<KanbanColumn>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new KanbanColumn(
                boardId,
                name,
                columnType,
                orderIndex));
    }

    public Result Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        Name = name.Trim();

        return Result.Success();
    }

    public Result ChangeOrder(int order)
    {
        if (order < 0)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        OrderIndex = order;

        return Result.Success();
    }

    public Result SetWipLimit(int limit)
    {
        if (limit < 0)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        WipLimit = limit;

        return Result.Success();
    }

    public Result ChangeColor(string color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        Color = color.Trim();

        return Result.Success();
    }

    public Result MarkAsCompletedColumn()
    {
        IsCompletedColumn = true;

        return Result.Success();
    }

    public Result UnmarkAsCompletedColumn()
    {
        IsCompletedColumn = false;

        return Result.Success();
    }

    public Result Activate()
    {
        IsActive = true;

        return Result.Success();
    }

    public Result Deactivate()
    {
        IsActive = false;

        return Result.Success();
    }
}