using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class OutboxDispatcher : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly OutboxChannel _channel;
    private readonly ILogger<OutboxDispatcher> _logger;
    private readonly OutboxOptions _options;


    public OutboxDispatcher(
        IServiceProvider serviceProvider,
        OutboxChannel channel,
        OutboxOptions options,
        ILogger<OutboxDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _channel = channel;
        _options = options;
        _logger = logger;
    }



    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Outbox Dispatcher started");


        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchAsync(
                    stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Outbox Dispatcher error");
            }


            await Task.Delay(
                _options.PollingMilliseconds,
                stoppingToken);
        }


        _logger.LogInformation(
            "Outbox Dispatcher stopped");
    }



    private async Task DispatchAsync(
        CancellationToken cancellationToken)
    {
        using IServiceScope scope =
            _serviceProvider.CreateScope();


        var repository =
            scope.ServiceProvider
                .GetRequiredService<IOutboxRepository>();


        var workerId = Guid.NewGuid().ToString();

        var messages =
            await repository.ClaimBatchAsync(
                _options.BatchSize,
                workerId,
                cancellationToken);



        if (messages.Count == 0)
            return;



        foreach (var message in messages)
        {
            await _channel.Writer.WriteAsync(
                message,
                cancellationToken);
        }


        _logger.LogInformation(
            "Dispatched {Count} outbox messages",
            messages.Count);
    }
}