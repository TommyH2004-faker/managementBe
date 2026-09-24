
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;
public sealed class ChecklistItemRepository
    : IChecklistItemRepository
{
    private readonly ApplicationDbContext _context;

    public ChecklistItemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ChecklistItem?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChecklistItems
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ChecklistItem>> GetByChecklistIdAsync(
        Guid checklistId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChecklistItems
            .Where(x =>
                x.ChecklistId == checklistId &&
                !x.IsDeleted)
            .OrderBy(x => x.OrderIndex)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ChecklistItem item,
        CancellationToken cancellationToken = default)
    {
        await _context.ChecklistItems.AddAsync(
            item,
            cancellationToken);
    }

    public void Remove(ChecklistItem item)
    {
        _context.ChecklistItems.Remove(item);
    }
}