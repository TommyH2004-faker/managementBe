using EnterpriseTaskManagement.Domain.Entities.Audit;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IActivityLogRepository
{
    Task<IReadOnlyList<ActivityLog>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ActivityLog activity,
        CancellationToken cancellationToken = default);
}