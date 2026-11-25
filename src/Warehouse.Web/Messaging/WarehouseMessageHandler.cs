using System.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Shared.Messaging;
using Warehouse.Web.Data;
using Warehouse.Web.Hubs;
using Warehouse.Web.Models;
using Warehouse.Web.Services;

namespace Warehouse.Web.Messaging;

public class WarehouseMessageHandler
{
    private static readonly string[] PaymentStatuses = ["Pending", "Declined", "Succeeded", "Refunded"];

    private readonly WarehouseDbContext _db;
    private readonly OrderFulfilmentService _fulfilment;
    private readonly DashboardNotifier _dashboard;
    private readonly ILogger<WarehouseMessageHandler> _logger;

    public WarehouseMessageHandler(
        WarehouseDbContext db,
        OrderFulfilmentService fulfilment,
        DashboardNotifier dashboard,
        ILogger<WarehouseMessageHandler> logger)
    {
        _db = db;
        _fulfilment = fulfilment;
        _dashboard = dashboard;
        _logger = logger;
    }

    public async Task<string> ApplyOrderPlacedAsync(OrderPlacedMessage message, CancellationToken ct)
    {
        ValidateOrderPlaced(message);

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        if (await _db.InboxMessages.AnyAsync(x => x.Id == message.MessageId, ct))
            return "Duplicate";

        var outcome = "Applied";

        // A retransmitted order (new MessageId, same order) must not create a second order.
        if (await _db.Orders.AnyAsync(o => o.ClientOrderId == message.OrderId, ct))
            outcome = "AlreadyExists";
        else
            _db.Orders.Add(MapOrder(message));

        _db.InboxMessages.Add(new InboxMessage
        {
            Id = message.MessageId,
            CorrelationId = message.OrderId,
            Type = nameof(OrderPlacedMessage),
            Outcome = outcome
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("Order {OrderNumber} ({OrderId}): {Outcome}.",
            message.OrderNumber, message.OrderId, outcome);

        if (outcome == "Applied")
            await _dashboard.OrderReceivedAsync(message.OrderNumber, message.Customer.Name,
                message.Totals.Total, message.Totals.Currency, ct);

        return outcome;
    }

    public async Task<string> ApplyPaymentResultAsync(PaymentResultMessage message, CancellationToken ct)
    {
        ValidatePaymentResult(message);

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        if (await _db.InboxMessages.AnyAsync(x => x.Id == message.MessageId, ct))
            return "Duplicate";

        // The payment can arrive before its order. Throwing a normal exception sends the
        // message to the retry queue, so it is tried again after a pause.
        var order = await _db.Orders.SingleOrDefaultAsync(o => o.ClientOrderId == message.OrderId, ct)
            ?? throw new InvalidOperationException("Order not yet present; retry this payment message.");

        var payments = await _db.OrderPayments
            .Where(p => p.WarehouseOrderId == order.Id)
            .ToListAsync(ct);

        var payment = payments.SingleOrDefault(p => p.PaymentId == message.PaymentId);
        var outcome = "Applied";

        if (payment is null)
        {
            payment = new OrderPayment
            {
                WarehouseOrderId = order.Id,
                PaymentId = message.PaymentId,
                Status = message.Status,
                Amount = message.Amount,
                Currency = message.Currency,
                TransactionId = message.TransactionId,
                FailureReason = message.FailureReason,
                CreatedAtUtc = message.OccurredAtUtc.UtcDateTime,
                UpdatedAtUtc = DateTime.UtcNow
            };

            _db.OrderPayments.Add(payment);
            payments.Add(payment);
        }
        else if (Rank(message.Status) < Rank(payment.Status))
        {
            // A delayed older event must not undo a newer state (Refunded is final).
            outcome = "IgnoredStale";
        }
        else
        {
            payment.Status = message.Status;
            payment.Amount = message.Amount;
            payment.TransactionId = message.TransactionId;
            payment.FailureReason = message.FailureReason;
            payment.UpdatedAtUtc = DateTime.UtcNow;
        }

        if (outcome == "Applied")
        {
            order.PaymentStatus = DerivePaymentStatus(payments);
            order.UpdatedAtUtc = DateTime.UtcNow;
        }

        _db.InboxMessages.Add(new InboxMessage
        {
            Id = message.MessageId,
            CorrelationId = message.OrderId,
            Type = nameof(PaymentResultMessage),
            Outcome = outcome
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("Payment {PaymentId} for order {OrderId}: {Status} ({Outcome}).",
            message.PaymentId, message.OrderId, message.Status, outcome);

        if (outcome == "Applied")
            await _dashboard.OrderChangedAsync(message.OrderId, $"Payment {message.Status.ToLowerInvariant()} for order {order.OrderNumber}", ct);

        return outcome;
    }

    // The customer asks to cancel. The warehouse decides: it cancels while nothing has left
    // the building, and refuses once the order is shipped.
    public Task<string> ApplyCancellationRequestedAsync(OrderCancellationRequestedMessage message, CancellationToken ct)
    {
        ValidateCancellation(message.Version, message.MessageId, message.OrderId, message.CorrelationId);
        return CancelAsync(message.MessageId, message.OrderId, nameof(OrderCancellationRequestedMessage),
            message.Reason, unpaidOnly: false, ct);
    }

    // The store cancelled an order that was never paid. This is a fact, not a request,
    // but it still only applies while the warehouse has not accepted the order.
    public Task<string> ApplyOrderCancelledAsync(OrderCancelledMessage message, CancellationToken ct)
    {
        ValidateCancellation(message.Version, message.MessageId, message.OrderId, message.CorrelationId);
        return CancelAsync(message.MessageId, message.OrderId, nameof(OrderCancelledMessage),
            message.Reason, unpaidOnly: true, ct);
    }

    private async Task<string> CancelAsync(
        Guid messageId, Guid clientOrderId, string type, string reason, bool unpaidOnly, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        if (await _db.InboxMessages.AnyAsync(x => x.Id == messageId, ct))
            return "Duplicate";

        // The cancel can arrive before its order. A normal exception means "try again later".
        var order = await _db.Orders
            .Where(o => o.ClientOrderId == clientOrderId)
            .Select(o => new { o.Id, o.Status, o.PaymentStatus })
            .SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Order not yet present; retry this cancellation message.");

        string outcome;

        if (order.Status is "Cancelled" or "Rejected")
            outcome = "NoChange";
        else if (order.Status is "Shipped" or "Delivered")
            outcome = "RefusedAlreadyShipped";
        else if (unpaidOnly && (order.Status != "Pending" || order.PaymentStatus == "Succeeded"))
            outcome = "IgnoredPaidOrder";
        else
        {
            var text = string.IsNullOrWhiteSpace(reason) ? "Cancelled by the customer." : reason;
            var result = await _fulfilment.CancelAsync(order.Id, text, ct);

            if (!result.Success)
                throw new InvalidOperationException(result.Message);

            outcome = "Cancelled";
        }

        _db.InboxMessages.Add(new InboxMessage
        {
            Id = messageId,
            CorrelationId = clientOrderId,
            Type = type,
            Outcome = outcome
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("{Type} for order {OrderId}: {Outcome}.", type, clientOrderId, outcome);

        if (outcome == "Cancelled")
            await _dashboard.OrderChangedAsync(clientOrderId, "An order was cancelled by the customer", ct);

        return outcome;
    }

    private static void ValidateCancellation(int version, Guid messageId, Guid orderId, Guid correlationId)
    {
        if (version != 1 || messageId == Guid.Empty || orderId == Guid.Empty || correlationId != orderId)
            throw new PermanentMessageException("Invalid cancellation message envelope.");
    }

    private static int Rank(string status) => Array.IndexOf(PaymentStatuses, status);

    private static string DerivePaymentStatus(List<OrderPayment> payments)
    {
        if (payments.Any(p => p.Status == "Succeeded")) return "Succeeded";
        if (payments.Any(p => p.Status == "Refunded")) return "Refunded";
        if (payments.Any(p => p.Status == "Declined")) return "Declined";
        return "Pending";
    }

    private static void ValidateOrderPlaced(OrderPlacedMessage m)
    {
        if (m.Version != 1 || m.MessageId == Guid.Empty || m.OrderId == Guid.Empty || m.CorrelationId != m.OrderId)
            throw new PermanentMessageException("Invalid order message envelope.");

        if (string.IsNullOrWhiteSpace(m.OrderNumber) || m.Items.Count == 0 || m.Items.Count > 100)
            throw new PermanentMessageException("Order has no number or an invalid number of items.");

        if (m.Items.Any(i => i.ProductId == Guid.Empty || i.Quantity <= 0 || i.UnitPrice < 0))
            throw new PermanentMessageException("Order contains an invalid line.");

        if (!PaymentStatuses.Contains(m.PaymentStatus))
            throw new PermanentMessageException($"Unknown payment status '{m.PaymentStatus}'.");
    }

    private static void ValidatePaymentResult(PaymentResultMessage m)
    {
        if (m.Version != 1 || m.MessageId == Guid.Empty || m.OrderId == Guid.Empty ||
            m.PaymentId == Guid.Empty || m.CorrelationId != m.OrderId)
            throw new PermanentMessageException("Invalid payment message envelope.");

        if (!PaymentStatuses.Contains(m.Status))
            throw new PermanentMessageException($"Unknown payment status '{m.Status}'.");

        if (m.Amount < 0)
            throw new PermanentMessageException("Payment amount cannot be negative.");
    }

    private static WarehouseOrder MapOrder(OrderPlacedMessage m) => new()
    {
        ClientOrderId = m.OrderId,
        OrderNumber = m.OrderNumber,
        CustomerId = m.Customer.CustomerId,
        CustomerName = m.Customer.Name,
        CustomerEmail = m.Customer.Email,
        CustomerPhone = m.Customer.Phone,
        Recipient = m.ShippingAddress.Recipient,
        ShippingPhone = m.ShippingAddress.Phone,
        AddressLine1 = m.ShippingAddress.Line1,
        AddressLine2 = m.ShippingAddress.Line2,
        City = m.ShippingAddress.City,
        Region = m.ShippingAddress.Region,
        PostalCode = m.ShippingAddress.PostalCode,
        Country = m.ShippingAddress.Country,
        Status = "Pending",
        PaymentStatus = m.PaymentStatus,
        ShippingMethod = m.ShippingMethod,
        CustomerNote = m.CustomerNote,
        Subtotal = m.Totals.Subtotal,
        Shipping = m.Totals.Shipping,
        Tax = m.Totals.Tax,
        Total = m.Totals.Total,
        Currency = m.Totals.Currency,
        CreatedAtUtc = m.OccurredAtUtc.UtcDateTime,
        Items = m.Items.Select(i => new WarehouseOrderItem
        {
            ClientProductId = i.ProductId,
            Sku = i.Sku,
            ProductName = i.Name,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };
}
