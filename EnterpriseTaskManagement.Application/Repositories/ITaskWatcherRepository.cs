using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskWatcherRepository
{
    Task<TaskWatcher?> GetAsync(Guid taskId, Guid employeeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskWatcher>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetWatcherUserIdsAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskWatcher>> GetActiveByProjectAndUserAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsWatchingAsync(Guid taskId, Guid employeeId, CancellationToken cancellationToken = default);
    Task AddAsync(TaskWatcher watcher, CancellationToken cancellationToken = default);
    Task DeleteAsync(TaskWatcher watcher, CancellationToken cancellationToken = default);
}
