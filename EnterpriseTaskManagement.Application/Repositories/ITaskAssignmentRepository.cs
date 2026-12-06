using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ITaskAssignmentRepository
{
    Task<IReadOnlyList<TaskAssignment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<TaskAssignment?> GetActiveAsync(
        Guid taskId,
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task<List<TaskAssignment>> GetActiveByProjectAndAssigneeAsync(
        Guid projectId,
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskAssignment assignment,
        CancellationToken cancellationToken = default);
}