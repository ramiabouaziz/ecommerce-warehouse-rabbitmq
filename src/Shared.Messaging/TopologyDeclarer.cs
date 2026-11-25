using RabbitMQ.Client;
using Shared.Contracts;

namespace Shared.Messaging;

public static class TopologyDeclarer
{
    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: MessageNames.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await DeclareQueueSetAsync(channel, Topology.Warehouse, "store.#", cancellationToken);
        await DeclareQueueSetAsync(channel, Topology.Store, "warehouse.#", cancellationToken);
    }

    private static async Task DeclareQueueSetAsync(
        IChannel channel, QueueNames names, string bindingKey, CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(
            queue: names.Main,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: names.Main,
            exchange: MessageNames.Exchange,
            routingKey: bindingKey,
            cancellationToken: cancellationToken);

        var retryArguments = new Dictionary<string, object?>
        {
            ["x-message-ttl"] = Topology.RetryDelayMilliseconds,
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = names.Main
        };

        await channel.QueueDeclareAsync(
            queue: names.Retry,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: retryArguments,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: names.Dead,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);
    }
}
