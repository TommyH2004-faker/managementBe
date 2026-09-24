
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskAttachmentRepository
    : ITaskAttachmentRepository
{
    private readonly ApplicationDbContext _context;

    public TaskAttachmentRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskAttachment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskAttachments
            .FirstOrDefaultAsync(
                x => x.Id == id &&
                     !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskAttachment>>
        GetByTaskIdAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
    {
        return await _context.TaskAttachments
            .Where(x =>
                x.TaskId == taskId &&
                !x.IsDeleted)
            .OrderByDescending(x => x.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TaskAttachment attachment,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskAttachments.AddAsync(
            attachment,
            cancellationToken);
    }
}