using System.Text.Json;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.Outbox;
using EnterpriseTaskManagement.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class OutboxRepository : IOutboxRepository
{
    private readonly ApplicationDbContext _context;

    public OutboxRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Guid aggregateId,
        IIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default,
        string? correlationId = null)
    {
        var eventType = integrationEvent.GetType();

        var message = new OutboxMessage(
            aggregateId,
            integrationEvent,
            JsonSerializer.Serialize(integrationEvent, eventType),
            correlationId);

        await _context.OutboxMessages.AddAsync(
            message,
            cancellationToken);
    }

    /// <summary>
    /// Lấy một batch event và lock các record bằng
    /// PostgreSQL FOR UPDATE SKIP LOCKED.
    /// Toàn bộ thao tác SELECT + UPDATE phải nằm trong cùng transaction.
    /// </summary>
    public async Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        string workerId,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            var messages =
                await _context.OutboxMessages
                    .FromSqlInterpolated($@"
                        SELECT *
                        FROM ""OutboxMessages""
                        WHERE
                            (
                                ""Status"" = 'Pending'
                                AND (""NextRetryAt"" IS NULL OR ""NextRetryAt"" <= NOW())
                                AND (""LockedUntil"" IS NULL OR ""LockedUntil"" < NOW())
                            )
                            OR
                            (
                                ""Status"" = 'Processing'
                                AND ""LockedUntil"" IS NOT NULL
                                AND ""LockedUntil"" < NOW()
                            )
                        ORDER BY ""OccurredOn""
                        LIMIT {batchSize}
                        FOR UPDATE SKIP LOCKED
                    ")
                    .AsTracking()
                    .ToListAsync(cancellationToken);

            if (messages.Count > 0)
            {
                foreach (var message in messages)
                {
                    message.MarkProcessing(workerId);
                }

                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return (IReadOnlyList<OutboxMessage>)messages;
        });
    }

    public async Task MarkAsProcessedAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var message =
            await _context.OutboxMessages.FindAsync(
                new object[] { id },
                cancellationToken);

        if (message is null)
        {
            return;
        }

        message.MarkProcessed();
    }

    public async Task MarkAsFailedAsync(
        Guid id,
        string error,
        CancellationToken cancellationToken = default)
    {
        var message =
            await _context.OutboxMessages.FindAsync(
                new object[] { id },
                cancellationToken);

        if (message is null)
        {
            return;
        }

        message.MarkFailed(error);
    }

    /// <summary>
    /// Commit tất cả thay đổi của batch.
    /// Chỉ gọi một lần sau khi xử lý toàn bộ batch.
    /// </summary>
    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}