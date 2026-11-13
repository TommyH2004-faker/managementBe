using System.Diagnostics;
using System.Text.Json;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Outbox;

using MediatR;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class OutboxProcessorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;

    private readonly ILogger<OutboxProcessorService> _logger;

    private readonly OutboxOptions _options;

    /// <summary>
    /// WorkerId cố định trong suốt vòng đời service.
    /// </summary>
    private readonly string _workerId =
        $"{Environment.MachineName}-{Guid.NewGuid():N}";

    public OutboxProcessorService(
        IServiceProvider serviceProvider,
        ILogger<OutboxProcessorService> logger,
        IOptions<OutboxOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Outbox Processor Started. WorkerId={WorkerId}",
            _workerId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while processing outbox.");
            }

            try
            {
                await Task.Delay(
                    _options.PollingMilliseconds,
                    stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Outbox Processor Stopped. WorkerId={WorkerId}",
            _workerId);
    }

    private async Task ProcessBatchAsync(
        CancellationToken cancellationToken)
    {
        using var scope =
            _serviceProvider.CreateScope();

        var repository =
            scope.ServiceProvider
                .GetRequiredService<IOutboxRepository>();

        var stopwatch = Stopwatch.StartNew();

        var messages =
            await repository.ClaimBatchAsync(
                _options.BatchSize,
                _workerId,
                cancellationToken);

        if (messages.Count == 0)
        {
            return;
        }

        _logger.LogInformation(
            "Worker {WorkerId} picked {Count} message(s). MessageIds={MessageIds}, CorrelationIds={CorrelationIds}",
            _workerId,
            messages.Count,
            string.Join(",", messages.Select(x => x.Id)),
            string.Join(",", messages.Select(x => x.CorrelationId ?? "none")));

        // Mỗi message chạy trên một IServiceScope độc lập để tránh xung đột đa luồng trên DbContext
        await Parallel.ForEachAsync(
            messages,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = _options.WorkerCount,
                CancellationToken = cancellationToken
            },
            async (message, token) =>
            {
                using var messageScope = _serviceProvider.CreateScope();
                var messagePublisher = messageScope.ServiceProvider.GetRequiredService<IPublisher>();

                await ProcessMessageAsync(
                    message,
                    messagePublisher,
                    token);
            });

        await repository.SaveChangesAsync(
            cancellationToken);

        stopwatch.Stop();

        _logger.LogInformation(
            "Worker {WorkerId} processed {Count} message(s) in {Elapsed} ms.",
            _workerId,
            messages.Count,
            stopwatch.ElapsedMilliseconds);
    }

    private async Task ProcessMessageAsync(
    OutboxMessage message,
    IPublisher publisher,
    CancellationToken cancellationToken)
{
    try
    {
        var integrationEvent = Deserialize(message);

        if (integrationEvent == null)
        {
            message.MarkFailed(
                "Cannot deserialize integration event.",
                _options.MaxRetry);

            if (message.IsDeadLetter)
            {
                _logger.LogWarning(
                    "Outbox message {MessageId} moved to dead-letter because event deserialization failed. CorrelationId={CorrelationId}",
                    message.Id,
                    message.CorrelationId);
            }

            return;
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(30));

        await publisher.Publish(
            integrationEvent,
            timeout.Token);

        message.MarkProcessed();

        _logger.LogDebug(
            "Outbox message {MessageId} processed successfully. CorrelationId={CorrelationId}",
            message.Id,
            message.CorrelationId);
    }
    catch (OperationCanceledException)
        when (cancellationToken.IsCancellationRequested)
    {
        // Application đang shutdown.
        // Không coi đây là lỗi của Outbox message.
        _logger.LogInformation(
            "Outbox message {MessageId} processing cancelled because application is stopping. CorrelationId={CorrelationId}",
            message.Id,
            message.CorrelationId);

        throw;
    }
    catch (OperationCanceledException)
    {
        // Cancellation do timeout 30 giây.
        message.MarkFailed(
            "Publishing timeout.",
            _options.MaxRetry);

        _logger.LogWarning(
            "Outbox message {MessageId} timed out. CorrelationId={CorrelationId}",
            message.Id,
            message.CorrelationId);
    }
    catch (Exception ex)
    {
        _logger.LogError(
            ex,
            "Failed to process outbox message {MessageId}. CorrelationId={CorrelationId}, InnerException={InnerException}",
            message.Id,
            message.CorrelationId,
            ex.InnerException?.ToString());

        message.MarkFailed(
            ex.Message,
            _options.MaxRetry);

        if (message.IsDeadLetter)
        {
            _logger.LogWarning(
                "Outbox message {MessageId} moved to dead-letter after reaching retry limit. CorrelationId={CorrelationId}",
                message.Id,
                message.CorrelationId);
        }
    }
}
            /// <summary>
    /// Deserialize integration event từ OutboxMessage.
    /// EventType nên lưu AssemblyQualifiedName để Type.GetType()
    /// luôn tìm thấy đúng kiểu dữ liệu.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            PropertyNameCaseInsensitive = true
        };

    private INotification? Deserialize(
        OutboxMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.EventType))
        {
            _logger.LogWarning(
                "Outbox message {MessageId} has empty EventType.",
                message.Id);

            return null;
        }

        if (string.IsNullOrWhiteSpace(message.EventData))
        {
            _logger.LogWarning(
                "Outbox message {MessageId} has empty EventData.",
                message.Id);

            return null;
        }

        try
        {
            var eventType = Type.GetType(
                message.EventType,
                throwOnError: false);

            if (eventType is null)
            {
                var typeNameOnly = message.EventType.Split(',', 2)[0].Trim();
                var shortName = typeNameOnly.Split('.').LastOrDefault();
                var appAssembly = typeof(EnterpriseTaskManagement.Application.AssemblyReference).Assembly;

                eventType = appAssembly.GetType(typeNameOnly, throwOnError: false)
                    ?? appAssembly.GetTypes().FirstOrDefault(t =>
                        typeof(INotification).IsAssignableFrom(t) &&
                        string.Equals(t.Name, shortName, StringComparison.Ordinal));
            }

            if (eventType is null)
            {
                _logger.LogError(
                    "Cannot resolve CLR type: {EventType}",
                    message.EventType);

                return null;
            }

            var integrationEvent =
                JsonSerializer.Deserialize(
                    message.EventData,
                    eventType,
                    JsonOptions);

            if (integrationEvent is not INotification notification)
            {
                _logger.LogError(
                    "Event {EventType} does not implement INotification.",
                    message.EventType);

                return null;
            }

            return notification;
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Invalid JSON for Outbox message {MessageId}.",
                message.Id);

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while deserializing Outbox message {MessageId}.",
                message.Id);

            return null;
        }
    }
}