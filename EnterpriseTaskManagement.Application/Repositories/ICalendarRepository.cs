using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Repositories;

public sealed record CalendarTaskDto(
    Guid Id,
    string Title,
    Guid ProjectId,
    string ProjectName,
    DateTime? StartDate,
    DateTime? DueDate,
    Domain.Enums.TaskManagementEnum.TaskStatus Status,
    TaskPriority Priority,
    bool IsOverdue,
    int Progress,
    DateTime CreatedAt
);

public interface ICalendarRepository
{
    Task<IReadOnlyList<CalendarTaskDto>> GetCalendarTasksAsync(
        DateTime startDate,
        DateTime endDate,
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}
