namespace EnterpriseTaskManagement.Domain.Entities.Kanban.Enums;

/// <summary>
/// Loại cột Kanban.
/// </summary>
public enum ColumnType
{
    Backlog = 1,

    Todo = 2,

    InProgress = 3,

    Review = 4,

    Testing = 5,

    Done = 6,

    Archive = 7
}