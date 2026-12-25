using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class EmailVerificationRepository
    : IEmailVerificationRepository
{
    private readonly ApplicationDbContext _context;

    public EmailVerificationRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<EmailVerification?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.EmailVerifications
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<EmailVerification?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        code = code.Trim();

        return await _context.EmailVerifications
            .FirstOrDefaultAsync(
                x => x.Code == code,
                cancellationToken);
    }
    public async Task<EmailVerification?> GetByEmailAndCodeAsync(
    string email,
    string code,
    CancellationToken cancellationToken = default)
{
    email = email.Trim().ToLowerInvariant();
    code = code.Trim();

    return await _context.EmailVerifications
        .Include(x => x.User)
        .FirstOrDefaultAsync(
            x =>
                x.Email.ToLower() == email &&
                x.Code == code,
            cancellationToken);
}
    public async Task<EmailVerification?> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return null;

        return await _context.EmailVerifications
            .Where(x =>
                x.UserId == userId &&
                !x.IsVerified &&
                x.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        EmailVerification verification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(verification);

        await _context.EmailVerifications.AddAsync(
            verification,
            cancellationToken);
    }

    public async Task InvalidatePendingByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return;

        var now = DateTime.UtcNow;
        var pending = await _context.EmailVerifications
            .Where(x => x.UserId == userId && !x.IsVerified && x.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var item in pending)
        {
            item.ExpireNow();
        }
    }

    public Task UpdateAsync(
        EmailVerification verification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(verification);

        _context.EmailVerifications.Update(verification);

        return Task.CompletedTask;
    }
}