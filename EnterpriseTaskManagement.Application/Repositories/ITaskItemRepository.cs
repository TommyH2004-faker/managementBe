using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskItemRepository
{
    Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);
    Task<PagedList<TaskCard>> GetAllTasksAsync(
    int page,
    int pageSize,
    string? search,
    string? status,
    Guid? projectId,
    Guid? assigneeId,
    string sortBy,
    string sortDirection,
    CancellationToken cancellationToken = default);
    Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(
    TaskItem task,
    CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> GetByBoardIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> GetByColumnIdAsync(
        Guid columnId,
        CancellationToken cancellationToken = default);

    Task<int> GetNextPositionAsync(
        Guid columnId,
        CancellationToken cancellationToken = default);

    Task<int> CountTasksExceedingEndDateAsync(
        Guid projectId,
        DateTime endDate,
        CancellationToken cancellationToken = default);

    Task<int> CountTasksBeforeStartDateAsync(
        Guid projectId,
        DateTime startDate,
        CancellationToken cancellationToken = default);

    Task<int> CountIncompleteTasksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> GetSubtasksAsync(
        Guid parentTaskId,
        CancellationToken cancellationToken = default);

    Task<int> CountTasksInColumnExcludingAsync(
        Guid columnId,
        Guid? excludeTaskId,
        CancellationToken cancellationToken = default);

    Task<List<string>> GetTitlesByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<(List<TaskItem> OverdueTasks, List<TaskItem> ReviewTasks)> GetRiskBottlenecksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> ReorderAsync(
        Guid columnId,
        Guid taskId,
        int position,
        Domain.Enums.TaskManagementEnum.TaskStatus newStatus,
        CancellationToken cancellationToken = default);

    void SetOriginalVersion(TaskItem task, uint expectedVersion) { }

    uint GetCurrentVersion(TaskItem task) => 0;
}