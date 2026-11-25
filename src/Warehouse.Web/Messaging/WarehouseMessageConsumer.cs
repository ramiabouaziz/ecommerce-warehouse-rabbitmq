using Shared.Contracts;
using Shared.Messaging;

namespace Warehouse.Web.Messaging;

public class WarehouseMessageConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<WarehouseMessageConsumer> _logger;

    public WarehouseMessageConsumer(
        IServiceScopeFactory scopeFactory,
        RabbitMqSettings settings,
        ILogger<WarehouseMessageConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var consumer = new RabbitMqConsumer(
            _settings,
            Topology.Warehouse,
            HandleAsync,
            log: text => _logger.LogInformation("{Message}", text));

        // The broker may not be up yet when the warehouse starts, so keep trying.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await consumer.StartAsync(stoppingToken);
                break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Could not start the warehouse consumer ({Error}). Retrying in 10 seconds.",
                    ex.GetType().Name);

                try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }
    }

    private async Task HandleAsync(IncomingMessage incoming, CancellationToken ct)
    {
        // A new scope per message, because the handler uses the scoped WarehouseDbContext.
        using var scope = _scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<WarehouseMessageHandler>();

        switch (incoming.RoutingKey)
        {
            case "store.order.placed.v1":
                await handler.ApplyOrderPlacedAsync(incoming.ReadAs<OrderPlacedMessage>(), ct);
                break;

            case "store.payment.result.v1":
                await handler.ApplyPaymentResultAsync(incoming.ReadAs<PaymentResultMessage>(), ct);
                break;

            case "store.order.cancellation-requested.v1":
                await handler.ApplyCancellationRequestedAsync(incoming.ReadAs<OrderCancellationRequestedMessage>(), ct);
                break;

            case "store.order.cancelled.v1":
                await handler.ApplyOrderCancelledAsync(incoming.ReadAs<OrderCancelledMessage>(), ct);
                break;

            default:
                throw new PermanentMessageException(
                    $"No handler yet for routing key '{incoming.RoutingKey}'.");
        }
    }
}
