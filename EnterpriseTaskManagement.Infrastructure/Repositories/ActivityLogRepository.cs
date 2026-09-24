
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ActivityLogRepository
    : IActivityLogRepository
{
    private readonly ApplicationDbContext _context;

    public ActivityLogRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ActivityLog>>
        GetByTaskIdAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
    {
        return await _context.ActivityLogs
            .Where(x => x.EntityId == taskId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ActivityLog activity,
        CancellationToken cancellationToken = default)
    {
        await _context.ActivityLogs.AddAsync(
            activity,
            cancellationToken);
    }
}