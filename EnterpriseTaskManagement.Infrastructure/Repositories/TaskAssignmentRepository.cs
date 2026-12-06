using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskAssignmentRepository
    : ITaskAssignmentRepository
{
    private readonly ApplicationDbContext _context;

    public TaskAssignmentRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskAssignment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskAssignments
            .Where(x => x.TaskId == taskId)
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskAssignment?> GetActiveAsync(
        Guid taskId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskAssignments
            .FirstOrDefaultAsync(
                x =>
                    x.TaskId == taskId &&
                    x.EmployeeId == employeeId &&
                    x.IsActive,
                cancellationToken);
    }

    public async Task<List<TaskAssignment>> GetActiveByProjectAndAssigneeAsync(
        Guid projectId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var relatedIds = await _context.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.UserId == employeeId || e.Id == employeeId)
            .Select(e => new { e.Id, e.UserId })
            .ToListAsync(cancellationToken);

        var candidateIds = new HashSet<Guid> { employeeId };
        foreach (var item in relatedIds)
        {
            if (item.Id != Guid.Empty) candidateIds.Add(item.Id);
            if (item.UserId != Guid.Empty) candidateIds.Add(item.UserId);
        }

        return await _context.TaskAssignments
            .Where(a => candidateIds.Contains(a.EmployeeId) && a.IsActive &&
                        _context.TaskItems.Any(t => t.Id == a.TaskId && t.ProjectId == projectId && !t.IsDeleted))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TaskAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskAssignments.AddAsync(
            assignment,
            cancellationToken);
    }
}