using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskWatcherRepository : ITaskWatcherRepository
{
    private readonly ApplicationDbContext _context;

    public TaskWatcherRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskWatcher?> GetAsync(Guid taskId, Guid employeeId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskWatchers
            .FirstOrDefaultAsync(w => w.TaskId == taskId && w.EmployeeId == employeeId && w.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskWatcher>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskWatchers
            .Where(w => w.TaskId == taskId && w.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetWatcherUserIdsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskWatchers
            .Where(w => w.TaskId == taskId && w.IsActive)
            .Select(w => w.EmployeeId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskWatcher>> GetActiveByProjectAndUserAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var candidateIds = new List<Guid> { userId };
        var employeeId = await _context.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.UserId == userId || e.Id == userId)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (employeeId.HasValue && employeeId.Value != Guid.Empty && !candidateIds.Contains(employeeId.Value))
            candidateIds.Add(employeeId.Value);

        return await (
            from w in _context.TaskWatchers
            join t in _context.TaskItems on w.TaskId equals t.Id
            where t.ProjectId == projectId && w.IsActive && candidateIds.Contains(w.EmployeeId)
            select w).ToListAsync(cancellationToken);
    }

    public async Task<bool> IsWatchingAsync(Guid taskId, Guid employeeId, CancellationToken cancellationToken = default)
    {
        return await _context.TaskWatchers
            .AnyAsync(w => w.TaskId == taskId && w.EmployeeId == employeeId && w.IsActive, cancellationToken);
    }

    public async Task AddAsync(TaskWatcher watcher, CancellationToken cancellationToken = default)
    {
        await _context.TaskWatchers.AddAsync(watcher, cancellationToken);
    }

    public Task DeleteAsync(TaskWatcher watcher, CancellationToken cancellationToken = default)
    {
        _context.TaskWatchers.Remove(watcher);
        return Task.CompletedTask;
    }
}
