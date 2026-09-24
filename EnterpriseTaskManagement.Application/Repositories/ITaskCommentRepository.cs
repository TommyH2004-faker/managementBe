using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface ITaskCommentRepository
{
    Task<TaskComment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default);

    void Remove(TaskComment comment);
}