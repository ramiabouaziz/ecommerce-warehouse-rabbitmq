using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Shared.Contracts;

namespace Shared.Messaging;

public class RabbitMqPublisher : IAsyncDisposable
{
    private readonly RabbitMqSettings _settings;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqPublisher(RabbitMqSettings settings)
    {
        _settings = settings;
    }

    public async Task PublishAsync(
        Guid messageId,
        Guid correlationId,
        string type,
        string routingKey,
        string payload,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var channel = await GetChannelAsync(cancellationToken);

            var properties = new BasicProperties
            {
                MessageId = messageId.ToString(),
                CorrelationId = correlationId.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Type = type,
                Headers = new Dictionary<string, object?> { ["version"] = 1 }
            };

            try
            {
                await channel.BasicPublishAsync(
                    exchange: MessageNames.Exchange,
                    routingKey: routingKey,
                    mandatory: true,
                    basicProperties: properties,
                    body: Encoding.UTF8.GetBytes(payload),
                    cancellationToken: cancellationToken);
            }
            catch (PublishException ex)
            {
                throw new InvalidOperationException(
                    $"Broker did not confirm message {messageId} (rejected or unroutable): {ex.Message}", ex);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        await CloseAsync();

        if (string.IsNullOrWhiteSpace(_settings.UserName) || string.IsNullOrWhiteSpace(_settings.Password))
            throw new InvalidOperationException("RabbitMq UserName and Password are not configured.");

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost,
            ClientProvidedName = "ecommerce-publisher"
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);

        var options = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await _connection.CreateChannelAsync(options, cancellationToken);
        await TopologyDeclarer.DeclareAsync(_channel, cancellationToken);

        return _channel;
    }

    private async Task CloseAsync()
    {
        try
        {
            if (_channel != null) await _channel.DisposeAsync();
            if (_connection != null) await _connection.DisposeAsync();
        }
        catch
        {
            // The old connection is already broken; we are replacing it anyway.
        }

        _channel = null;
        _connection = null;
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _lock.Dispose();
    }
}
