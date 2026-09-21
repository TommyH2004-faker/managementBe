namespace EnterpriseTaskManagement.Domain.Enums.KanbanEnum;

/// <summary>
/// Loại cột Kanban.
/// </summary>
public enum ColumnType
{

    Todo = 1, // Chưa thực hiện

    InProgress = 2, // Đang thực hiện

    Review = 3, // Đang xem xét

    Done = 4, // Hoàn thành

}