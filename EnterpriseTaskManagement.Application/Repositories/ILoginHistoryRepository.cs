// Application/Repositories/ILoginHistoryRepository.cs
using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface ILoginHistoryRepository
{
    Task AddAsync(LoginHistory loginHistory, CancellationToken cancellationToken);

    Task<LoginHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IEnumerable<LoginHistory>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IEnumerable<LoginHistory>> GetSuccessfulLoginsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IEnumerable<LoginHistory>> GetFailedLoginsByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IEnumerable<LoginHistory>> GetByDateRangeAsync(
        Guid userId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken);

    Task<IEnumerable<LoginHistory>> GetBySessionIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<int> CountRecentFailedLoginsAsync(
        Guid userId,
        int minutesBack = 5,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<string>> GetUniqueIpAddressesByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> IsNewIpAddressAsync(
        Guid userId,
        string ipAddress,
        CancellationToken cancellationToken);

    void Update(LoginHistory loginHistory);

    void Delete(LoginHistory loginHistory);

    Task DeleteOldLoginHistoriesAsync(
        int daysOld = 90,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
}