using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IPermissionRepository
{
    Task<Permission?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<Permission>> GetAllAsync(
    CancellationToken cancellationToken);
    Task<IReadOnlyList<Permission>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);
     Task<bool> IsCodeExist(
        string code,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(
         Guid Id,
        CancellationToken cancellationToken = default);
    Task AddAsync(
        Permission permission,
        CancellationToken cancellationToken = default);    Task<PagedList<Permission>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        string? sortBy,
        bool sortDescending,
        CancellationToken cancellationToken);
    Task<Permission> UpdateAsync(
        Permission permission,
        CancellationToken cancellationToken = default);
}
