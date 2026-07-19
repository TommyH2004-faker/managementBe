namespace EnterpriseTaskManagement.Domain.Entities.TaskManagement.Enums;

/// <summary>
/// Trạng thái Task.
/// </summary>
public enum TaskStatus
{
    Backlog = 1,

    Todo = 2,

    InProgress = 3,

    Review = 4,

    Testing = 5,

    Done = 6,

    Cancelled = 7
}