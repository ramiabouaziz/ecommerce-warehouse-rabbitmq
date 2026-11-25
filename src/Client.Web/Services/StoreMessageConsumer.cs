using Shared.Messaging;

namespace OnlineStore.Web.Services;

public sealed class StoreMessageConsumer(
    IServiceScopeFactory scopeFactory,
    RabbitMqSettings settings,
    ILogger<StoreMessageConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var consumer = new RabbitMqConsumer(
            settings,
            Topology.Store,
            HandleAsync,
            log: text => logger.LogInformation("{Message}", text));

        // The broker may not be up yet when the store starts, so keep trying.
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
                logger.LogWarning("Could not start the store consumer ({Error}). Retrying in 10 seconds.",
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
        try
        {
            // A new scope per message, because the handlers use the scoped StoreDbContext.
            using var scope = scopeFactory.CreateScope();
            var services = scope.ServiceProvider;

            switch (incoming.RoutingKey)
            {
                case "warehouse.order.status.v1":
                {
                    var message = incoming.ReadAs<OrderStatusChangedMessage>();
                    await services.GetRequiredService<IOrderStatusUpdateHandler>().ApplyAsync(message, ct);
                    break;
                }
                case "warehouse.product.updated.v1":
                {
                    var message = incoming.ReadAs<ProductUpdatedMessage>();
                    await services.GetRequiredService<ICatalogUpdateHandler>().ApplyProductAsync(message, ct);
                    break;
                }
                case "warehouse.stock.changed.v1":
                {
                    var message = incoming.ReadAs<StockChangedMessage>();
                    await services.GetRequiredService<ICatalogUpdateHandler>().ApplyStockAsync(message, ct);
                    break;
                }
                default:
                    throw new PermanentMessageException($"Unsupported routing key '{incoming.RoutingKey}'.");
            }
        }
        catch (StoreException ex) when (!ex.Message.Contains("retry", StringComparison.OrdinalIgnoreCase))
        {
            // The handler rejected the content itself (invalid transition, bad payload...).
            // Trying again can never fix that, so it goes to the dead queue.
            throw new PermanentMessageException(ex.Message, ex);
        }
    }
}
