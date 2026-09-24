using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskLabelRepository
{
    Task<TaskLabel?> GetByTaskAndLabelAsync(
        Guid taskId,
        Guid labelId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskLabel>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskLabel taskLabel,
        CancellationToken cancellationToken = default);
}