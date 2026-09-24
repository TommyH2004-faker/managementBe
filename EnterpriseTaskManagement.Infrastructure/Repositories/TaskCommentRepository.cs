
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskCommentRepository : ITaskCommentRepository
{
    private readonly ApplicationDbContext _context;

    public TaskCommentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskComment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskComments
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskComments
            .Where(x =>
                x.TaskId == taskId &&
                !x.IsDeleted)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskComments.AddAsync(
            comment,
            cancellationToken);
    }

    public void Remove(TaskComment comment)
    {
        _context.TaskComments.Remove(comment);
    }
}