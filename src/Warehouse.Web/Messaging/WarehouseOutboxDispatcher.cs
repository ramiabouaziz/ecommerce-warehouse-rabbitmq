using Microsoft.EntityFrameworkCore;
using Shared.Messaging;
using Warehouse.Web.Data;

namespace Warehouse.Web.Messaging;

// Sends the warehouse's outbox messages to RabbitMQ. A message is marked as sent only after
// the broker has confirmed it. If RabbitMQ or the store is offline, the messages just wait.
public class WarehouseOutboxDispatcher : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqPublisher _publisher;
    private readonly ILogger<WarehouseOutboxDispatcher> _logger;

    public WarehouseOutboxDispatcher(
        IServiceScopeFactory scopeFactory,
        RabbitMqPublisher publisher,
        ILogger<WarehouseOutboxDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Warehouse outbox dispatcher started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await DispatchBatchAsync(stoppingToken);

                if (result == DispatchResult.Failed)
                    await Task.Delay(ErrorDelay, stoppingToken);
                else if (result == DispatchResult.NothingToSend)
                    await Task.Delay(IdleDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Warehouse outbox dispatch cycle failed.");

                try { await Task.Delay(ErrorDelay, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        _logger.LogInformation("Warehouse outbox dispatcher stopped.");
    }

    private async Task<DispatchResult> DispatchBatchAsync(CancellationToken ct)
    {
        // A new scope per cycle: WarehouseDbContext is scoped and must not live in a singleton.
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();

        var rows = await db.OutboxMessages
            .Where(x => x.SentAtUtc == null)
            .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (rows.Count == 0)
            return DispatchResult.NothingToSend;

        foreach (var row in rows)
        {
            try
            {
                await _publisher.PublishAsync(
                    row.Id, row.CorrelationId, row.Type, row.RoutingKey, row.Payload, ct);

                row.SentAtUtc = DateTime.UtcNow;
                row.Attempts++;
                row.LastError = null;
                await db.SaveChangesAsync(ct);

                _logger.LogInformation("Published {MessageType} {MessageId} to {RoutingKey}.",
                    row.Type, row.Id, row.RoutingKey);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var error = $"{ex.GetType().Name}: {ex.Message}";

                row.Attempts++;
                row.LastError = error.Length > 300 ? error[..300] : error;
                await db.SaveChangesAsync(ct);

                _logger.LogWarning("Could not publish {MessageType} {MessageId}: {Error}",
                    row.Type, row.Id, ex.GetType().Name);

                // Stop here so later messages never overtake this one.
                return DispatchResult.Failed;
            }
        }

        return DispatchResult.Sent;
    }

    private enum DispatchResult
    {
        NothingToSend,
        Sent,
        Failed
    }
}
