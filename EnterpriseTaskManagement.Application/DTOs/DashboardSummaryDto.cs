namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record DashboardSummaryDto(
    int TotalDepartments,
    int TotalEmployees,
    int TotalProjects,
    int TotalTasks,
    int CompletedTasks,
    int TasksCompletedLast28Days,
    int InProgressTasks,
    int OverdueTasks,
    int TasksDueToday,
    IReadOnlyList<DashboardTaskStatusDto> TasksByStatus,
    IReadOnlyList<DashboardTaskPriorityDto> TasksByPriority,
    bool IsPersonalTaskScope = false);
