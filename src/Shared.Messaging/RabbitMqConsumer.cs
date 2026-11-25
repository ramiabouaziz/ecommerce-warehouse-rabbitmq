using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Shared.Messaging;

public class RabbitMqConsumer : IAsyncDisposable
{
    private const string AttemptHeader = "x-attempt";
    private const string RoutingKeyHeader = "x-original-routing-key";

    private readonly RabbitMqSettings _settings;
    private readonly QueueNames _queues;
    private readonly Func<IncomingMessage, CancellationToken, Task> _handler;
    private readonly int _maxAttempts;
    private readonly Action<string> _log;
    private readonly CancellationTokenSource _stopping = new();

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqConsumer(
        RabbitMqSettings settings,
        QueueNames queues,
        Func<IncomingMessage, CancellationToken, Task> handler,
        int maxAttempts = 5,
        Action<string>? log = null)
    {
        _settings = settings;
        _queues = queues;
        _handler = handler;
        _maxAttempts = maxAttempts;
        _log = log ?? (_ => { });
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.UserName) || string.IsNullOrWhiteSpace(_settings.Password))
            throw new InvalidOperationException("RabbitMq UserName and Password are not configured.");

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost,
            ClientProvidedName = "ecommerce-consumer-" + _queues.Main
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);

        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await _connection.CreateChannelAsync(options, cancellationToken);
        await TopologyDeclarer.DeclareAsync(_channel, cancellationToken);

        // One unacknowledged message at a time keeps processing in order.
        await _channel.BasicQosAsync(0, 1, false, cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnReceivedAsync;

        await _channel.BasicConsumeAsync(
            queue: _queues.Main,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        _log($"Consuming from {_queues.Main}");
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            await HandleDeliveryAsync(ea);
        }
        catch (Exception ex)
        {
            // We could not ack, retry or dead-letter (for example the broker dropped).
            // Leaving the message unacknowledged makes RabbitMQ redeliver it.
            _log($"Could not finish handling delivery {ea.DeliveryTag}: {ex.Message}");
        }
    }

    private async Task HandleDeliveryAsync(BasicDeliverEventArgs ea)
    {
        var channel = _channel!;
        var props = ea.BasicProperties;

        // Copy the payload now: the library reuses this memory after we return.
        var payload = Encoding.UTF8.GetString(ea.Body.Span);

        var failuresSoFar = int.TryParse(ReadHeader(props, AttemptHeader), out var n) ? n : 0;
        var routingKey = ReadHeader(props, RoutingKeyHeader) ?? ea.RoutingKey;

        if (!Guid.TryParse(props.MessageId, out var messageId))
        {
            await MoveAsync(ea, payload, _queues.Dead, failuresSoFar, routingKey,
                "Message has no valid MessageId");
            return;
        }

        Guid.TryParse(props.CorrelationId, out var correlationId);
        var message = new IncomingMessage(messageId, correlationId, props.Type ?? "", routingKey, payload);

        try
        {
            await _handler(message, _stopping.Token);
            await channel.BasicAckAsync(ea.DeliveryTag, false);
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
            // Shutting down: do not ack, the message will be delivered again later.
        }
        catch (PermanentMessageException ex)
        {
            _log($"Message {messageId} is permanently bad: {ex.Message}");
            await MoveAsync(ea, payload, _queues.Dead, failuresSoFar, routingKey, ex.Message);
        }
        catch (Exception ex)
        {
            var failures = failuresSoFar + 1;

            if (failures >= _maxAttempts)
            {
                _log($"Message {messageId} failed {failures} times, giving up");
                await MoveAsync(ea, payload, _queues.Dead, failures, routingKey,
                    $"Gave up after {failures} attempts. Last error: {ex.GetType().Name}: {ex.Message}");
            }
            else
            {
                _log($"Message {messageId} failed (attempt {failures}), retrying later: {ex.Message}");
                await MoveAsync(ea, payload, _queues.Retry, failures, routingKey, null);
            }
        }
    }

    // Copies the message to the retry or dead queue, and only then acknowledges the original.
    private async Task MoveAsync(
        BasicDeliverEventArgs ea, string payload, string targetQueue,
        int failures, string routingKey, string? reason)
    {
        var channel = _channel!;
        var source = ea.BasicProperties;

        var headers = source.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(source.Headers);

        headers[AttemptHeader] = failures;
        headers[RoutingKeyHeader] = routingKey;

        if (reason != null)
        {
            headers["x-dead-reason"] = reason.Length > 500 ? reason[..500] : reason;
            headers["x-dead-at"] = DateTimeOffset.UtcNow.ToString("O");
            headers["x-dead-from-queue"] = _queues.Main;
        }

        var properties = new BasicProperties
        {
            MessageId = source.MessageId,
            CorrelationId = source.CorrelationId,
            ContentType = source.ContentType,
            Type = source.Type,
            DeliveryMode = DeliveryModes.Persistent,
            Headers = headers
        };

        // The empty exchange name is RabbitMQ's default exchange: it routes by queue name.
        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: targetQueue,
            mandatory: true,
            basicProperties: properties,
            body: Encoding.UTF8.GetBytes(payload));

        await channel.BasicAckAsync(ea.DeliveryTag, false);
    }

    private static string? ReadHeader(IReadOnlyBasicProperties props, string name)
    {
        if (props.Headers is null || !props.Headers.TryGetValue(name, out var value) || value is null)
            return null;

        return value is byte[] bytes ? Encoding.UTF8.GetString(bytes) : value.ToString();
    }

    public async ValueTask DisposeAsync()
    {
        _stopping.Cancel();

        try
        {
            if (_channel != null) await _channel.DisposeAsync();
            if (_connection != null) await _connection.DisposeAsync();
        }
        catch
        {
            // Already closed.
        }

        _stopping.Dispose();
    }
}
