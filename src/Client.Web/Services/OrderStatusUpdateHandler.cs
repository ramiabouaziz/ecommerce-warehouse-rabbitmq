namespace OnlineStore.Web.Services;
public sealed record StatusUpdateResult(string Outcome, Guid OrderId, string? UserId, OrderStatus? Status)
{
    public bool Changed => Outcome == "Applied";
}
public interface IOrderStatusUpdateHandler
{
    Task<StatusUpdateResult> ApplyAsync(OrderStatusChangedMessage message, CancellationToken ct = default);
}
public interface IIncomingOrderStore
{
    Task<StatusUpdateResult> ApplyAtomicallyAsync(OrderStatusChangedMessage message, CancellationToken ct = default);
}
public interface IOrderNotifier
{
    Task NotifyAsync(string userId, Guid orderId, OrderStatus status, CancellationToken ct = default);
}
public sealed class OrderStatusUpdateHandler(IIncomingOrderStore store, IOrderNotifier notifier, ILogger<OrderStatusUpdateHandler> logger) : IOrderStatusUpdateHandler
{
    public async Task<StatusUpdateResult> ApplyAsync(OrderStatusChangedMessage message, CancellationToken ct = default)
    {
        if (message.Version != 1 || message.MessageId == Guid.Empty || message.OrderId == Guid.Empty ||
            message.CorrelationId != message.OrderId || message.WarehouseSequence <= 0)
            throw new StoreException("Invalid status message envelope or sequence.");
        var result = await store.ApplyAtomicallyAsync(message, ct);
        logger.LogInformation("Incoming status message {MessageId}: {Outcome} for {OrderId}.", message.MessageId, result.Outcome, message.OrderId);
        if (result.Changed && result.UserId is not null && result.Status.HasValue)
        {
            // The SQL transaction is already committed. A disconnected browser must not cause a broker retry.
            try { await notifier.NotifyAsync(result.UserId, result.OrderId, result.Status.Value, ct); }
            catch (Exception ex) { logger.LogWarning(ex, "Status persisted; live notification unavailable for {OrderId}. Browser polling will recover.", result.OrderId); }
        }
        return result;
    }
}
public sealed class SqlIncomingOrderStore(StoreDbContext db, IPaymentService gateway, IOrderEventPublisher events) : IIncomingOrderStore
{
    public async Task<StatusUpdateResult> ApplyAtomicallyAsync(OrderStatusChangedMessage message, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.InboxMessages.AnyAsync(x => x.Id == message.MessageId, ct))
            return new("Duplicate", message.OrderId, null, null);
        var order = await db.Orders.Include(x => x.Payments).Include(x => x.Reservations).ThenInclude(x => x.Product).AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == message.OrderId, ct) ?? throw new StoreException("Order not yet present; retry this message.");
        var outcome = "Applied";
        if (message.WarehouseSequence <= order.WarehouseSequence) outcome = "IgnoredStale";
        else
        {
            if (!Enum.TryParse<OrderStatus>(message.NewStatus, false, out var next) || !Enum.IsDefined(next))
                throw new StoreException("Unknown warehouse order status.");
            if (!OrderStateRules.CanReceive(order.Status, next)) throw new StoreException($"Invalid transition from {order.Status} to {next}.");
            if (next == OrderStatus.Rejected && string.IsNullOrWhiteSpace(message.Reason)) throw new StoreException("A rejection reason is required.");
            if (next == OrderStatus.Shipped && string.IsNullOrWhiteSpace(message.TrackingNumber) && string.IsNullOrWhiteSpace(order.TrackingNumber))
                throw new StoreException("A tracking number is required when shipping an order.");
            if (message.Reason?.Length > 500 || message.TrackingNumber?.Length > 100) throw new StoreException("Status message fields exceed the contract limits.");
            if (next is OrderStatus.Accepted or OrderStatus.Packing or OrderStatus.Shipped or OrderStatus.Delivered)
            {
                if (!order.Payments.Any(x => x.Status == PaymentStatus.Succeeded)) throw new StoreException("An unpaid order cannot be fulfilled.");
            }
            order.Status = next; order.WarehouseSequence = message.WarehouseSequence; order.UpdatedAtUtc = DateTimeOffset.UtcNow;
            if (next == OrderStatus.Rejected) order.RejectionReason = message.Reason;
            if (!string.IsNullOrWhiteSpace(message.TrackingNumber)) order.TrackingNumber = message.TrackingNumber;
            if (next is OrderStatus.Packing or OrderStatus.Shipped or OrderStatus.Delivered) order.CancellationRequested = false;
            if (next is OrderStatus.Rejected or OrderStatus.Cancelled)
            {
                order.CancellationRequested = false;
                OrderService.ReleaseReservations(order);
                foreach (var payment in order.Payments.Where(x => x.Status == PaymentStatus.Succeeded))
                {
                    payment.RefundTransactionId = await gateway.RefundAsync(payment.TransactionId, payment.Amount, order.Id, ct);
                    payment.Status = PaymentStatus.Refunded; payment.RefundedAtUtc = DateTimeOffset.UtcNow;
                    events.Queue(new PaymentResultMessage { CorrelationId = order.Id, OrderId = order.Id, PaymentId = payment.Id,
                        Status = "Refunded", Amount = payment.Amount, Currency = order.Currency, TransactionId = payment.RefundTransactionId });
                }
            }
            db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, Status = next, SourceMessageId = message.MessageId,
                Note = message.Reason ?? OrderStateRules.Label(next), OccurredAtUtc = message.OccurredAtUtc });
        }
        db.InboxMessages.Add(new InboxMessage { Id = message.MessageId, CorrelationId = order.Id, Type = nameof(OrderStatusChangedMessage), Outcome = outcome });
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return new(outcome, order.Id, order.UserId, order.Status);
    }
}
