using EnterpriseTaskManagement.Domain.Entities.TaskManagement;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface IChecklistItemRepository
{
    Task<ChecklistItem?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChecklistItem>> GetByChecklistIdAsync(
        Guid checklistId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ChecklistItem item,
        CancellationToken cancellationToken = default);

    void Remove(ChecklistItem item);
}