using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Repositories;
public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameWithRolesAndPermissionsAsync(
    string username,
    CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<PagedList<User>> GetPagedAsync(
    int pageNumber,
    int pageSize,
    string? search,
    string? sortBy,
    bool sortDescending,
    CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
    
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRolesAndPermissionsAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> ExistsByUsernameAsync(
    string username,
    Guid? excludeUserId = null,
    CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasVerifiedEmailAsync(
        Guid userId,
        string email,
        CancellationToken cancellationToken = default);

    Task<int> CountActiveSuperAdminsAsync(
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByPhoneNumberAsync(
        string phoneNumber,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default);

    Task UpdateLastSeenAsync(
        Guid userId,
        DateTime seenAt,
        CancellationToken cancellationToken = default);
}