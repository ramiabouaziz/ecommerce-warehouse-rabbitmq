using System.Text.Json;
namespace OnlineStore.Web.Services;
public interface IOrderEventPublisher
{
    // Stages a message in this DbContext. The calling business transaction commits it.
    void Queue(IntegrationMessage message);
}
public sealed class OutboxOrderEventPublisher(StoreDbContext db, ILogger<OutboxOrderEventPublisher> logger) : IOrderEventPublisher
{
    public void Queue(IntegrationMessage message)
    {
        if (message.MessageId == Guid.Empty || message.CorrelationId == Guid.Empty || message.Version != 1)
            throw new StoreException("Invalid outgoing message envelope.");
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = message.MessageId, CorrelationId = message.CorrelationId,
            Type = message.GetType().Name, RoutingKey = MessageNames.RoutingKey(message),
            Payload = JsonSerializer.Serialize(message, message.GetType(), new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            CreatedAtUtc = message.OccurredAtUtc
        });
        logger.LogInformation("Staged {MessageType} {MessageId} for {CorrelationId}; persistence occurs at transaction commit.",
            message.GetType().Name, message.MessageId, message.CorrelationId);
    }
}
public interface IOutboxDeliveryRecorder
{
    Task MarkDeliveredAsync(Guid messageId, CancellationToken ct = default);
    Task RecordFailureAsync(Guid messageId, string error, CancellationToken ct = default);
}
/// <summary>Called by Member 3 only AFTER broker publisher confirmation. This does not publish anything.</summary>
public sealed class OutboxDeliveryRecorder(StoreDbContext db, IOrderNotifier notifier, ILogger<OutboxDeliveryRecorder> logger) : IOutboxDeliveryRecorder
{
    public async Task MarkDeliveredAsync(Guid messageId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var row = await db.OutboxMessages.SingleOrDefaultAsync(x => x.Id == messageId, ct)
            ?? throw new StoreException("Outgoing message does not exist.");
        if (row.State == OutboxState.Sent) return;
        row.State = OutboxState.Sent; row.SentAtUtc = DateTimeOffset.UtcNow; row.LastError = null; row.Attempts++;
        Order? changedOrder = null;
        if (row.Type == nameof(OrderPlacedMessage) || row.Type == nameof(PaymentResultMessage))
        {
            var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == row.CorrelationId, ct);
            var orderPublicationConfirmed = row.Type == nameof(OrderPlacedMessage) ||
                await db.OutboxMessages.AnyAsync(x => x.CorrelationId == row.CorrelationId && x.Type == nameof(OrderPlacedMessage) && x.State == OutboxState.Sent, ct);
            // A retry may have succeeded locally while only the earlier declined messages have
            // reached the broker. Do not label that order Sent until its successful payment
            // is present in an acknowledged OrderPlaced snapshot or PaymentResult message.
            var confirmed = await db.OutboxMessages
                .Where(x => x.CorrelationId == row.CorrelationId && (x.State == OutboxState.Sent || x.Id == messageId)
                    && (x.Type == nameof(OrderPlacedMessage) || x.Type == nameof(PaymentResultMessage)))
                .Select(x => new { x.Type, x.Payload }).ToListAsync(ct);
            var successfulPaymentConfirmed = confirmed.Any(x => ContainsSuccessfulPayment(x.Type, x.Payload));
            if (order?.Status == OrderStatus.Paid && orderPublicationConfirmed && successfulPaymentConfirmed)
            {
                changedOrder = order;
                order.Status = OrderStatus.SentToWarehouse; order.UpdatedAtUtc = DateTimeOffset.UtcNow;
                db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, Status = order.Status,
                    Note = "Paid order publication confirmed by the message broker." });
            }
        }
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        logger.LogInformation("Broker-confirmed delivery recorded for message {MessageId}.", messageId);
        if (changedOrder is not null)
        {
            try { await notifier.NotifyAsync(changedOrder.UserId, changedOrder.Id, changedOrder.Status, ct); }
            catch (Exception ex) { logger.LogWarning(ex, "Publication recorded; browser notification unavailable for {OrderId}.", changedOrder.Id); }
        }
    }
    private static bool ContainsSuccessfulPayment(string type, string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var property = type == nameof(OrderPlacedMessage) ? "paymentStatus" : "status";
        return document.RootElement.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String && value.GetString() == "Succeeded";
    }
    public async Task RecordFailureAsync(Guid messageId, string error, CancellationToken ct = default)
    {
        var row = await db.OutboxMessages.SingleOrDefaultAsync(x => x.Id == messageId, ct)
            ?? throw new StoreException("Outgoing message does not exist.");
        if (row.State == OutboxState.Sent) return;
        row.Attempts++; row.LastError = error.Length > 1000 ? error[..1000] : error;
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Publication failed for {MessageId}; it remains Pending for retry.", messageId);
    }
}
