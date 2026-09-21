using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class KanbanColumnRepository : IKanbanColumnRepository
{
    private readonly ApplicationDbContext _db;

    public KanbanColumnRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(
        KanbanColumn column,
        CancellationToken cancellationToken = default)
    {
        await _db.KanbanColumns.AddAsync(
            column,
            cancellationToken);
    }

    public Task<KanbanColumn?> GetByIdAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanColumns
            .FirstOrDefaultAsync(
                x => x.Id == columnId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<KanbanColumn>> GetByBoardIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return await _db.KanbanColumns
            .AsNoTracking()
            .Where(x => x.BoardId == boardId)
            .OrderBy(x => x.OrderIndex)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanColumns
            .AnyAsync(
                x => x.Id == columnId,
                cancellationToken);
    }

    public Task<bool> ExistsInBoardAsync(
        Guid columnId,
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanColumns
            .AnyAsync(
                x =>
                    x.Id == columnId &&
                    x.BoardId == boardId,
                cancellationToken);
    }

    public Task<int> CountTasksAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        return _db.TaskItems
            .CountAsync(
                x =>
                    x.ColumnId == columnId &&
                    !x.IsArchived &&
                    !x.IsDeleted,
                cancellationToken);
    }
}