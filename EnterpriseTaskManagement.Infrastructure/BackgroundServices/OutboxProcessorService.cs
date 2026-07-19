// Infrastructure/BackgroundServices/OutboxProcessorService.cs
using Microsoft.Extensions.DependencyInjection;

using EnterpriseTaskManagement.Domain.Common.Events;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using EnterpriseTaskManagement.Infrastructure.Outbox;
using System.Text.Json;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public class OutboxProcessorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxProcessorService> _logger;
    private const int ProcessIntervalMs = 5000; // Chạy mỗi 5 giây

    public OutboxProcessorService(
        IServiceProvider serviceProvider,
        ILogger<OutboxProcessorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox Processor Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxAsync(stoppingToken);
                await Task.Delay(ProcessIntervalMs, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error in Outbox Processor Service");
            }
        }

        _logger.LogInformation("Outbox Processor Service stopped");
    }

    private async Task ProcessOutboxAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var outboxRepository = scope.ServiceProvider
            .GetRequiredService<IOutboxRepository>();
        var eventDispatcher = scope.ServiceProvider
            .GetRequiredService<IDomainEventDispatcher>();

        // Lấy các message chưa xử lý
        var unprocessedMessages = await outboxRepository
            .GetUnprocessedAsync(maxRetries: 3, cancellationToken);

        if (!unprocessedMessages.Any())
            return;

        _logger.LogInformation(
            "Processing {MessageCount} outbox messages",
            unprocessedMessages.Count());

        foreach (var message in unprocessedMessages)
        {
            try
            {
                // Deserialize event từ JSON
                var domainEvent = DeserializeDomainEvent(message);

                if (domainEvent == null)
                {
                    _logger.LogWarning(
                        "Unable to deserialize event: {EventType}",
                        message.EventType);
                    continue;
                }

                // Dispatch event
                await eventDispatcher.DispatchAsync(
                    new[] { domainEvent },
                    cancellationToken);

                // Mark as processed
                await outboxRepository.MarkAsProcessedAsync(
                    message.Id,
                    cancellationToken);

                _logger.LogInformation(
                    "Successfully processed outbox message: {MessageId}, Event: {EventType}",
                    message.Id,
                    message.EventType);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing outbox message: {MessageId}",
                    message.Id);

                await outboxRepository.MarkAsFailedAsync(
                    message.Id,
                    ex.Message,
                    cancellationToken);
            }
        }
    }

    private IDomainEvent? DeserializeDomainEvent(OutboxMessage message)
    {
        try
        {
            // Lấy type từ EventType string (fully qualified name)
            var eventType = Type.GetType(message.EventType);
            if (eventType == null)
            {
                _logger.LogWarning(
                    "Event type not found: {EventType}",
                    message.EventType);
                return null;
            }

            var eventData = JsonSerializer.Deserialize(
                message.EventData,
                eventType);

            return (IDomainEvent?)eventData;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error deserializing domain event: {EventType}",
                message.EventType);
            return null;
        }
    }
}