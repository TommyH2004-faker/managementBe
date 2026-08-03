using System.Text.Json;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Outbox;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;


public sealed class OutboxWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly OutboxChannel _channel;
    private readonly ILogger<OutboxWorker> _logger;



    public OutboxWorker(
        IServiceProvider serviceProvider,
        OutboxChannel channel,
        ILogger<OutboxWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _channel = channel;
        _logger = logger;
    }



    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Outbox Worker started");


        await foreach (
            var message in _channel.Reader.ReadAllAsync(
                stoppingToken))
        {
            try
            {
                await ProcessMessageAsync(
                    message,
                    stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Worker failed processing message {Id}",
                    message.Id);
            }
        }


        _logger.LogInformation(
            "Outbox Worker stopped");
    }





    private async Task ProcessMessageAsync(
        OutboxMessage message,
        CancellationToken cancellationToken)
    {

        // MỖI EVENT 1 SCOPE RIÊNG
        using IServiceScope scope =
            _serviceProvider.CreateScope();



        var repository =
            scope.ServiceProvider
                .GetRequiredService<IOutboxRepository>();


        var publisher =
            scope.ServiceProvider
                .GetRequiredService<IPublisher>();



        try
        {

            var integrationEvent =
                Deserialize(message);



            if (integrationEvent is null)
            {
                await repository.MarkAsFailedAsync(
                    message.Id,
                    "Cannot deserialize event",
                    cancellationToken);

                return;
            }



            await publisher.Publish(
                integrationEvent,
                cancellationToken);



            await repository.MarkAsProcessedAsync(
                message.Id,
                cancellationToken);



            _logger.LogInformation(
                "Processed Outbox Event {EventType}",
                message.EventType);

        }
        catch(Exception ex)
        {

            _logger.LogError(
                ex,
                "Error processing event {EventType}",
                message.EventType);



            await repository.MarkAsFailedAsync(
                message.Id,
                ex.Message,
                cancellationToken);
        }
    }





    private INotification? Deserialize(
        OutboxMessage message)
    {
        try
        {

            var type =
                Type.GetType(
                    message.EventType);



            if(type == null)
            {
                _logger.LogWarning(
                    "Event type not found {Type}",
                    message.EventType);

                return null;
            }



            return JsonSerializer.Deserialize(
                    message.EventData,
                    type)
                as INotification;

        }
        catch(Exception ex)
        {
            _logger.LogError(
                ex,
                "Deserialize failed {Type}",
                message.EventType);

            return null;
        }
    }
}