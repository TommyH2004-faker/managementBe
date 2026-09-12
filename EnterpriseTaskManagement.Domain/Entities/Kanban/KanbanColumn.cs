using EnterpriseTaskManagement.Domain.Common;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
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

        IsCompletedColumn = false;

        IsActive = true;
    }

    /// <summary>
    /// Board.
    /// </summary>
    public Guid BoardId { get; private set; }

    /// <summary>
    /// Tên cột.
    /// </summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// Loại cột.
    /// </summary>
    public ColumnType ColumnType { get; private set; }
    
    /// <summary>
    /// Thứ tự hiển thị.
    /// </summary>
    public int OrderIndex { get; private set; }

    /// <summary>
    /// Giới hạn số Task trong cột.
    /// 0 = Không giới hạn.
    /// </summary>
    public int WipLimit { get; private set; }

    public string Color { get; private set; } = "#6c757d";
    private readonly List<TaskItem> _tasks = new();

    public IReadOnlyCollection<TaskItem> Tasks
        => _tasks.AsReadOnly();
    public KanbanBoard Board { get; private set; } = default!;

    // private readonly List<KanbanCard> _cards = new();

    // public IReadOnlyCollection<KanbanCard> Cards
    //     => _cards.AsReadOnly();
    /// <summary>
    /// Đây có phải cột hoàn thành.
    /// </summary>
    public bool IsCompletedColumn { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<KanbanColumn> Create(
        Guid boardId,
        string name,
        ColumnType columnType,
        int orderIndex)
    {
        if (boardId == Guid.Empty)
            return Result.Failure<KanbanColumn>(
                CommonErrors.Validation);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<KanbanColumn>(
                CommonErrors.Validation);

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
            return Result.Failure(CommonErrors.Validation);

        Name = name.Trim();

        return Result.Success();
    }

    public Result ChangeOrder(int order)
    {
        if (order < 0)
            return Result.Failure(CommonErrors.Validation);

        OrderIndex = order;

        return Result.Success();
    }

    public Result SetWipLimit(int limit)
    {
        if (limit < 0)
            return Result.Failure(CommonErrors.Validation);

        WipLimit = limit;

        return Result.Success();
    }

    public Result MarkAsCompletedColumn()
    {
        IsCompletedColumn = true;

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