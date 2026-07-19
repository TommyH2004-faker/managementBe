// Infrastructure/Persistence/Repositories/OutboxRepository.cs
using Microsoft.EntityFrameworkCore;
using EnterpriseTaskManagement.Infrastructure.Outbox;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

public interface IOutboxRepository
{
    Task<IEnumerable<OutboxMessage>> GetUnprocessedAsync(
        int maxRetries = 3,
        CancellationToken cancellationToken = default);
    
    Task MarkAsProcessedAsync(
        Guid outboxMessageId,
        CancellationToken cancellationToken = default);
    
    Task MarkAsFailedAsync(
        Guid outboxMessageId,
        string error,
        CancellationToken cancellationToken = default);
}

public class OutboxRepository : IOutboxRepository
{
    private readonly ApplicationDbContext _context;

    public OutboxRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<OutboxMessage>> GetUnprocessedAsync(
        int maxRetries = 3,
        CancellationToken cancellationToken = default)
    {
        return await _context.OutboxMessages
            .Where(x => !x.IsProcessed && x.RetryCount < maxRetries)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsProcessedAsync(
        Guid outboxMessageId,
        CancellationToken cancellationToken = default)
    {
        var message = await _context.OutboxMessages.FindAsync(
            new object[] { outboxMessageId },
            cancellationToken: cancellationToken);

        if (message != null)
        {
            message.MarkAsProcessed();
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAsFailedAsync(
        Guid outboxMessageId,
        string error,
        CancellationToken cancellationToken = default)
    {
        var message = await _context.OutboxMessages.FindAsync(
            new object[] { outboxMessageId },
            cancellationToken: cancellationToken);

        if (message != null)
        {
            message.IncrementRetry(error);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}