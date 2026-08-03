using System.Threading.Channels;
using EnterpriseTaskManagement.Domain.Entities.Outbox;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class OutboxChannel
{
    private readonly Channel<OutboxMessage> _channel;


    public OutboxChannel(
        OutboxOptions options)
    {
        _channel = Channel.CreateBounded<OutboxMessage>(
            new BoundedChannelOptions(
                options.ChannelCapacity)
            {
                FullMode =
                    BoundedChannelFullMode.Wait,

                SingleWriter = true,

                SingleReader = false
            });
    }


    public ChannelReader<OutboxMessage> Reader
        => _channel.Reader;


    public ChannelWriter<OutboxMessage> Writer
        => _channel.Writer;
}