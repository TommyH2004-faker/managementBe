using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Entities.Kanban;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IKanbanBoardRepository
{
    Task<IReadOnlyList<BoardSummary>> GetBoardsDetailAsync(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BoardSummary>> GetBoardsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
    Task AddAsync(
        KanbanBoard board,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskCard>> GetProjectTasksAsync(
    Guid projectId,
    CancellationToken cancellationToken = default);
    Task<KanbanBoard?> GetByIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default);
    Task<bool> BoardExistsAsync(
    Guid projectId,
    Guid boardId,
    CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskCard>> GetBoardTasksAsync(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken = default);
    Task<KanbanBoard?> GetByIdWithColumnsAsync(
        Guid boardId,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsProjectBoardAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(
        Guid boardId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsInProjectAsync(
        Guid boardId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KanbanBoard>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
    Task<BoardDetail?> GetBoardDetailAsync(Guid projectId, Guid boardId, CancellationToken cancellationToken);
}