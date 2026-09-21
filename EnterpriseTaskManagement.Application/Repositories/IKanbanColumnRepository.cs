using EnterpriseTaskManagement.Domain.Entities.Kanban;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IKanbanColumnRepository
{
    Task AddAsync(
        KanbanColumn column,
        CancellationToken cancellationToken = default);

    Task<KanbanColumn?> GetByIdAsync(
        Guid columnId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KanbanColumn>> GetByBoardIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid columnId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsInBoardAsync(
        Guid columnId,
        Guid boardId,
        CancellationToken cancellationToken = default);

    Task<int> CountTasksAsync(
        Guid columnId,
        CancellationToken cancellationToken = default);
}