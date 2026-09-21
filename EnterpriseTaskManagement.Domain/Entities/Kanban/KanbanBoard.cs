using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;

namespace EnterpriseTaskManagement.Domain.Entities.Kanban;

/// <summary>
/// Bảng Kanban của dự án.
/// </summary>
public sealed class KanbanBoard : AggregateRoot
{
    private KanbanBoard()
    {
    }

    private KanbanBoard(
        Guid projectId,
        string name,
        string description
        )
    {
        ProjectId = projectId;
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
    
        IsDefault = false;
        IsActive = true;
    }

    public Guid ProjectId { get; private set; }

    public Project Project { get; private set; } = default!;

    private readonly List<KanbanColumn> _columns = new();

    public IReadOnlyCollection<KanbanColumn> Columns
        => _columns.AsReadOnly();

    public string Name { get; private set; } = default!;

    public string Description { get; private set; } = string.Empty;

    public BoardType BoardType { get; private set; }

    public bool IsDefault { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<KanbanBoard> Create(
        Guid projectId,
        string name,
        string description)
    {
        if (projectId == Guid.Empty)
        {
            return Result.Failure<KanbanBoard>(
                CommonErrors.Validation);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<KanbanBoard>(
                CommonErrors.Validation);
        }

        return Result.Success(
            new KanbanBoard(
                projectId,
                name,
                description));
    }

    public Result CreateDefaultColumns()
    {
        var defaultColumns = new[]
        {
            ("Todo", ColumnType.Todo),
            ("In Progress", ColumnType.InProgress),
            ("Review", ColumnType.Review),
            ("Done", ColumnType.Done)
        };

        for (var i = 0; i < defaultColumns.Length; i++)
        {
            var (name, columnType) = defaultColumns[i];

            var columnResult = KanbanColumn.Create(
                Id,
                name,
                columnType,
                i);

            if (columnResult.IsFailure)
            {
                return Result.Failure(
                    columnResult.Error);
            }

            var column = columnResult.Value!;

            if (columnType == ColumnType.Done)
            {
                var result =
                    column.MarkAsCompletedColumn();

                if (result.IsFailure)
                {
                    return Result.Failure(result.Error);
                }
            }

            _columns.Add(column);
        }

        return Result.Success();
    }

    public Result AddColumn(KanbanColumn column)
    {
        if (column is null)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (column.BoardId != Id)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        if (_columns.Any(x => x.Id == column.Id))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        _columns.Add(column);

        return Result.Success();
    }

    public Result Update(
        string name,
        string description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }

    public Result SetDefault()
    {
        IsDefault = true;

        return Result.Success();
    }

    public Result RemoveDefault()
    {
        IsDefault = false;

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