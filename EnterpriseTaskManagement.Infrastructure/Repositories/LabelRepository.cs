

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories.TaskManagement;

public sealed class LabelRepository : ILabelRepository
{
    private readonly ApplicationDbContext _context;

    public LabelRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Label?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Labels
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Label>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Labels
            .Where(x =>
                x.ProjectId == projectId &&
                !x.IsDeleted)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Label label,
        CancellationToken cancellationToken = default)
    {
        await _context.Labels.AddAsync(
            label,
            cancellationToken);
    }
}