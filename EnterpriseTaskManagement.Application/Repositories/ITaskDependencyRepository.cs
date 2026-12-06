using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskDependencyRepository
{
    Task<TaskDependency?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskDependency>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskDependency>> GetPredecessorsAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskDependency>> GetSuccessorsAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid predecessorTaskId, Guid successorTaskId, CancellationToken cancellationToken = default);
    Task<bool> HasCycleAsync(Guid predecessorTaskId, Guid successorTaskId, CancellationToken cancellationToken = default);
    Task AddAsync(TaskDependency dependency, CancellationToken cancellationToken = default);
    Task DeleteAsync(TaskDependency dependency, CancellationToken cancellationToken = default);
}
