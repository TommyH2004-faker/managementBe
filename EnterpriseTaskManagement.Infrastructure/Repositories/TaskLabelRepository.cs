
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories.TaskManagement;

public sealed class TaskLabelRepository : ITaskLabelRepository
{
    private readonly ApplicationDbContext _context;

    public TaskLabelRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskLabel?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskLabels
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<TaskLabel?> GetByTaskAndLabelAsync(
        Guid taskId,
        Guid labelId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskLabels
            .FirstOrDefaultAsync(
                x =>
                    x.TaskId == taskId &&
                    x.LabelId == labelId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskLabel>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskLabels
            .Where(x =>
                x.TaskId == taskId &&
                x.IsActive)
            .OrderBy(x => x.AssignedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TaskLabel taskLabel,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskLabels.AddAsync(
            taskLabel,
            cancellationToken);
    }
}