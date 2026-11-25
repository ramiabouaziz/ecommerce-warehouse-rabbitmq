using Shared.Messaging;

namespace OnlineStore.Web.Services;

public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    RabbitMqPublisher publisher,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Outbox dispatcher started.");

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
                logger.LogError(ex, "Outbox dispatch cycle failed.");

                try { await Task.Delay(ErrorDelay, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        logger.LogInformation("Outbox dispatcher stopped.");
    }

    private async Task<DispatchResult> DispatchBatchAsync(CancellationToken ct)
    {
        // A new scope per cycle: StoreDbContext is scoped and must not live in a singleton.
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        var recorder = scope.ServiceProvider.GetRequiredService<IOutboxDeliveryRecorder>();

        var rows = await db.OutboxMessages
            .AsNoTracking()
            .Where(x => x.State == OutboxState.Pending)
            .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (rows.Count == 0)
            return DispatchResult.NothingToSend;

        foreach (var row in rows)
        {
            try
            {
                await publisher.PublishAsync(
                    row.Id, row.CorrelationId, row.Type, row.RoutingKey, row.Payload, ct);

                await recorder.MarkDeliveredAsync(row.Id, ct);

                logger.LogInformation("Published {MessageType} {MessageId} to {RoutingKey}.",
                    row.Type, row.Id, row.RoutingKey);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var error = $"{ex.GetType().Name}: {ex.Message}";
                await recorder.RecordFailureAsync(row.Id, error.Length > 300 ? error[..300] : error, ct);

                logger.LogWarning("Could not publish {MessageType} {MessageId}: {Error}",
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
