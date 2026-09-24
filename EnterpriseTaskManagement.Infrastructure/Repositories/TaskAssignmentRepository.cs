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

    public async Task AddAsync(
        TaskAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskAssignments.AddAsync(
            assignment,
            cancellationToken);
    }
}