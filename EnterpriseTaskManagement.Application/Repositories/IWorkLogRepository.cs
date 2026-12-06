using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IWorkLogRepository
{
    Task<WorkLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkLog>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkLog>> GetByUserIdAsync(Guid userId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<decimal> GetTotalHoursByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task AddAsync(WorkLog workLog, CancellationToken cancellationToken = default);
    Task UpdateAsync(WorkLog workLog, CancellationToken cancellationToken = default);
    Task DeleteAsync(WorkLog workLog, CancellationToken cancellationToken = default);
}
