// using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

// namespace EnterpriseTaskManagement.Application.Repositories;

// public interface IChecklistRepository
// {
//     Task<Checklist?> GetByIdAsync(
//         Guid id,
//         CancellationToken cancellationToken = default);

//     Task<IReadOnlyList<Checklist>> GetByTaskIdAsync(
//         Guid taskId,
//         CancellationToken cancellationToken = default);

//     Task AddAsync(
//         Checklist checklist,
//         CancellationToken cancellationToken = default);
// }
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IChecklistRepository
{
    Task<Checklist?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Checklist>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Checklist checklist,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tính lại Progress của Task từ ChecklistItems
    /// và cập nhật ngược lên Parent Task.
    /// </summary>
    Task RecalculateTaskProgressAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);
}