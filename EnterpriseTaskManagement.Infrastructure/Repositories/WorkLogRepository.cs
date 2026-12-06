using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class WorkLogRepository : IWorkLogRepository
{
    private readonly ApplicationDbContext _context;

    public WorkLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<WorkLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.WorkLogs
            .FirstOrDefaultAsync(w => w.Id == id && !w.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkLog>> GetByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.WorkLogs
            .Where(w => w.TaskId == taskId && !w.IsDeleted)
            .OrderByDescending(w => w.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkLog>> GetByUserIdAsync(Guid userId, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
    {
        var query = _context.WorkLogs
            .Where(w => w.EmployeeId == userId && !w.IsDeleted);

        if (fromDate.HasValue)
            query = query.Where(w => w.StartTime >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(w => w.EndTime <= toDate.Value);

        return await query
            .OrderByDescending(w => w.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetTotalHoursByTaskIdAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        return await _context.WorkLogs
            .Where(w => w.TaskId == taskId && !w.IsDeleted)
            .SumAsync(w => (decimal?)w.Hours, cancellationToken) ?? 0m;
    }

    public async Task AddAsync(WorkLog workLog, CancellationToken cancellationToken = default)
    {
        await _context.WorkLogs.AddAsync(workLog, cancellationToken);
    }

    public Task UpdateAsync(WorkLog workLog, CancellationToken cancellationToken = default)
    {
        _context.WorkLogs.Update(workLog);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(WorkLog workLog, CancellationToken cancellationToken = default)
    {
        workLog.Delete();
        _context.WorkLogs.Update(workLog);
        return Task.CompletedTask;
    }
}
