// Application/Repositories/IUserSessionRepository.cs
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IUserSessionRepository 
{
    Task<UserSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<(int Active, int Expired, int Revoked)> GetStatusCountsForManagementAsync(
        string? username,
        DateTime now,
        CancellationToken cancellationToken,
        Guid? userId = null);
    
    Task<IReadOnlyList<UserSession>> GetAllActiveSessionsAsync(
        CancellationToken cancellationToken = default);

    Task<IEnumerable<UserSession>> GetAllActiveSessionsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);
    Task<(
        IReadOnlyList<UserSession> Items,
        int TotalCount)> GetPagedForManagementAsync(
            string? username,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            Guid? userId = null);
    Task<IEnumerable<UserSession>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<UserSession?> GetBySessionTokenAsync(
        Guid sessionToken,
        CancellationToken cancellationToken);

    Task<UserSession?> GetActiveBySessionTokenAsync(
        Guid sessionToken,
        CancellationToken cancellationToken);

    Task AddAsync(UserSession session, CancellationToken cancellationToken);
    
    void Update(UserSession session);

    void Delete(UserSession session);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task<UserSession?> GetOldestActiveSessionByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<int> CountActiveSessionsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);
}