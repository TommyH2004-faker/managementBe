// Infrastructure/Persistence/ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;

using EnterpriseTaskManagement.Domain.Common.Events;
using Microsoft.Extensions.Logging;
using EnterpriseTaskManagement.Infrastructure.Outbox;
using System.Text.Json;
using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<ApplicationDbContext> _logger;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IDomainEventDispatcher eventDispatcher,
        ILogger<ApplicationDbContext> logger)
        : base(options)
    {
        _eventDispatcher = eventDispatcher;
        _logger = logger;
    }

    public DbSet<OutboxMessage> OutboxMessages { get; set; }


    /// <summary>
    /// Override SaveChangesAsync để lưu Outbox + Event
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        using var transaction = await Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Bước 1: Lấy tất cả aggregate roots có domain events
            var aggregateRoots = ChangeTracker
                .Entries<BaseEntity>()
                .Where(x => x.Entity.DomainEvents.Any())
                .ToList();

            var domainEvents = aggregateRoots
                .SelectMany(x => x.Entity.DomainEvents)
                .ToList();

            // Bước 2: Lưu Outbox Messages vào database
            var outboxMessages = new List<OutboxMessage>();
            foreach (var entry in aggregateRoots)
            {
                foreach (var domainEvent in entry.Entity.DomainEvents)
                {
                    var eventData = JsonSerializer.Serialize(domainEvent);
                    var outboxMessage = new OutboxMessage(
                        entry.Entity.Id,
                        domainEvent,
                        eventData);

                    outboxMessages.Add(outboxMessage);
                    OutboxMessages.Add(outboxMessage);
                }
            }

            // Bước 3: Lưu tất cả vào database (trong cùng 1 transaction)
            var result = await base.SaveChangesAsync(cancellationToken);

            // Bước 4: Commit transaction
            await transaction.CommitAsync(cancellationToken);

            // Bước 5: Clear domain events sau khi lưu thành công
            foreach (var aggregateRoot in aggregateRoots)
            {
                aggregateRoot.Entity.ClearDomainEvents();
            }

            _logger.LogInformation(
                "Saved {AggregateCount} aggregates with {EventCount} domain events",
                aggregateRoots.Count,
                domainEvents.Count);

            return result;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(
                ex,
                "Error saving changes. Transaction rolled back.");
            throw;
        }
    }
}