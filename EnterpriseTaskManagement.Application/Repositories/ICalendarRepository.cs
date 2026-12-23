using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Repositories;

public sealed record CalendarMetaDto(
    string Role,
    string DefaultView,
    string DefaultScope,
    bool CanCreate,
    bool CanDragReschedule,
    bool CanFilterByMember
);

public sealed record CalendarAssigneeDto(
    Guid Id,
    string Name,
    string? Avatar
);

public sealed record CalendarTaskDto(
    Guid Id,
    string Title,
    string Description,
    Guid ProjectId,
    string ProjectName,
    Guid BoardId,
    Guid ColumnId,
    DateTime? StartDate,
    DateTime? DueDate,
    Domain.Enums.TaskManagementEnum.TaskStatus Status,
    TaskPriority Priority,
    bool IsOverdue,
    int Progress,
    DateTime CreatedAt,
    IReadOnlyList<CalendarAssigneeDto> Assignees,
    string SpanType,
    bool CanEdit,
    bool CanRemind,
    uint Version = 0,
    bool IsAssignedToMe = false,
    bool IsCreatedByMe = false,
    bool IsDelegatedByMe = false
);

public sealed record CalendarFilterOptions(
    string Scope = "mine",
    Guid? ProjectId = null,
    Guid? AssigneeId = null,
    Domain.Enums.TaskManagementEnum.TaskStatus? Status = null,
    TaskPriority? Priority = null,
    bool IncludeCreatedByMe = false,
    bool UnassignedOnly = false,
    bool IsAdmin = false,
    bool OverdueOnly = false
);

public sealed record CalendarTasksResponseDto(
    CalendarMetaDto Meta,
    IReadOnlyList<CalendarTaskDto> Items
);

public sealed record CalendarSummaryDto(
    CalendarMetaDto Meta,
    int Overdue,
    int Today,
    int ThisWeek,
    int Unscheduled,
    int? Unassigned
);

public sealed record CalendarWorkloadDayDto(
    string Date,
    int TotalTasks,
    int OpenTasks,
    int OverdueTasks,
    bool IsOverloaded,
    IReadOnlyList<CalendarTaskDto> Tasks
);

public sealed record CalendarMemberWorkloadDto(
    Guid? MemberId,
    string MemberName,
    string? Avatar,
    bool IsUnassignedBucket,
    int TotalOpenInPeriod,
    int OverloadedDaysCount,
    IReadOnlyList<CalendarWorkloadDayDto> Days
);

public sealed record CalendarWorkloadResponseDto(
    CalendarMetaDto Meta,
    IReadOnlyList<CalendarMemberWorkloadDto> Rows
);

public interface ICalendarRepository
{
    Task<IReadOnlyList<Guid>> ResolveUserAndEmployeeIdsAsync(
        Guid userOrEmployeeId,
        CancellationToken cancellationToken = default);

    Task<CalendarMetaDto> GetMetaAsync(
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CalendarTaskDto>> GetCalendarTasksAsync(
        DateTime startDate,
        DateTime endDate,
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default,
        bool includeCreatedByMe = false,
        CalendarFilterOptions? filterOptions = null);

    Task<IReadOnlyList<CalendarTaskDto>> GetUnscheduledTasksAsync(
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default,
        bool includeCreatedByMe = false,
        CalendarFilterOptions? filterOptions = null);

    Task<CalendarSummaryDto> GetSummaryAsync(
        Guid currentUserId,
        CalendarFilterOptions filterOptions,
        CancellationToken cancellationToken = default);

    Task<CalendarWorkloadResponseDto> GetWorkloadAsync(
        DateTime startDate,
        DateTime endDate,
        Guid currentUserId,
        CalendarFilterOptions filterOptions,
        CancellationToken cancellationToken = default);
}
