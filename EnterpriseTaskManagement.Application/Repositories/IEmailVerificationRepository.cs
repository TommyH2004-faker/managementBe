using EnterpriseTaskManagement.Domain.Entities.Identity;

namespace EnterpriseTaskManagement.Application.Repositories;

public interface IEmailVerificationRepository
{
    Task<EmailVerification?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EmailVerification?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<EmailVerification?> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
    Task<EmailVerification?> GetByEmailAndCodeAsync(
    string email,
    string code,
    CancellationToken cancellationToken = default);
    Task AddAsync(
        EmailVerification verification,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        EmailVerification verification,
        CancellationToken cancellationToken = default);

    Task InvalidatePendingByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}