using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskItemRepository
{
    Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(
        Guid taskId,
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

    Task<TaskItem?> ReorderAsync(
        Guid columnId,
        Guid taskId,
        int position,
        CancellationToken cancellationToken = default);
}