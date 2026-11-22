using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
namespace OnlineStore.Web.Services;
public interface IOrderService
{
    Task<Order> CheckoutAsync(string userId, CheckoutVm model, CancellationToken ct = default);
    Task<Order> RetryPaymentAsync(string userId, RetryPaymentVm model, CancellationToken ct = default);
    Task CancelAsync(string userId, Guid orderId, CancellationToken ct = default);
}
public sealed class OrderService(StoreDbContext db, IOrderTotalCalculator totals, IPaymentService gateway,
    IOrderEventPublisher events, IOptions<StoreOptions> options, ILogger<OrderService> logger) : IOrderService
{
    public async Task<Order> CheckoutAsync(string userId, CheckoutVm model, CancellationToken ct = default)
    {
        if (model.IdempotencyKey == Guid.Empty) throw new StoreException("Refresh checkout and try again.");
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var existing = await db.Orders.Include(x => x.Payments).SingleOrDefaultAsync(x => x.CheckoutKey == model.IdempotencyKey, ct);
            if (existing is not null)
            {
                if (existing.UserId != userId) throw new StoreException("Invalid checkout token.");
                return existing;
            }
            var user = await db.Users.SingleAsync(x => x.Id == userId, ct);
            var cart = await db.Carts.Include(x => x.Items).ThenInclude(x => x.Product).SingleOrDefaultAsync(x => x.UserId == userId, ct);
            if (cart is null || cart.Items.Count == 0) throw new StoreException("Your bag is empty.");
            foreach (var line in cart.Items) CartRules.ValidateQuantity(line.Quantity, line.Product.AvailableStock, line.Product.IsActive);
            var address = await ResolveAddressAsync(userId, model, ct);
            var calculated = totals.Calculate(cart.Items.Select(x => (x.Product.Price, x.Quantity)), model.ShippingMethod);
            // Only the deterministic, local mock runs inside this SQL transaction. A real provider needs
            // a staged payment/webhook workflow; see INTEGRATION.md before replacing IPaymentService.
            var decision = await gateway.ChargeAsync(model.Payment, calculated.Total, model.IdempotencyKey, ct);
            var order = new Order
            {
                CheckoutKey = model.IdempotencyKey, UserId = userId,
                ShippingMethod = model.ShippingMethod, Subtotal = calculated.Subtotal, Shipping = calculated.Shipping,
                Tax = calculated.Tax, Total = calculated.Total, Currency = options.Value.Currency,
                Recipient = address.Recipient, Phone = address.Phone, AddressLine1 = address.Line1,
                AddressLine2 = address.Line2, City = address.City, Region = address.Region,
                PostalCode = address.PostalCode, Country = address.Country, Note = model.Note,
                Status = decision.Succeeded ? OrderStatus.Paid : OrderStatus.PendingPayment
            };
            order.Number = $"NV-{DateTimeOffset.UtcNow:yyMMdd}-{order.Id.ToString("N")[..12].ToUpperInvariant()}";
            foreach (var line in cart.Items)
            {
                order.Items.Add(new OrderItem { ProductId = line.ProductId, Sku = line.Product.Sku,
                    ProductName = line.Product.Name, ImageUrl = line.Product.ImageUrl, Quantity = line.Quantity, UnitPrice = line.Product.Price });
                if (decision.Succeeded)
                {
                    line.Product.ReservedQuantity += line.Quantity;
                    order.Reservations.Add(new StockReservation { ProductId = line.ProductId, Quantity = line.Quantity });
                    line.Product.Popularity += line.Quantity;
                }
            }
            var payment = NewPayment(order.Id, model.IdempotencyKey, calculated.Total, decision);
            order.Payments.Add(payment);
            order.History.Add(new OrderStatusHistory { Status = order.Status,
                Note = decision.Succeeded ? "Test payment completed. Order is queued for warehouse delivery." : decision.FailureReason ?? "Awaiting payment." });
            db.Orders.Add(order);
            db.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
            events.Queue(new OrderPlacedMessage
            {
                CorrelationId = order.Id, OrderId = order.Id, OrderNumber = order.Number,
                Customer = new(user.Id, user.FullName, user.Email ?? "", user.PhoneNumber ?? ""),
                ShippingAddress = address, Items = order.Items.Select(x => new OrderLineSnapshot(x.ProductId, x.Sku, x.ProductName, x.Quantity, x.UnitPrice)).ToList(),
                Totals = new(order.Subtotal, order.Shipping, order.Tax, order.Total, order.Currency),
                ShippingMethod = order.ShippingMethod.ToString(), CustomerNote = order.Note, PaymentStatus = payment.Status.ToString(), PaymentTransactionId = payment.TransactionId
            });
            QueuePayment(order, payment);
            await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
            logger.LogInformation("Committed order {OrderId}, payment result and outbox records atomically.", order.Id);
            return order;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();
            var prior = await db.Orders.Include(x => x.Payments).SingleOrDefaultAsync(x => x.UserId == userId && x.CheckoutKey == model.IdempotencyKey, ct);
            if (prior is not null) return prior;
            throw new StoreException("The checkout changed while being submitted. Refresh and try again.");
        }
        catch (DbUpdateConcurrencyException) { throw new StoreException("Stock changed during checkout. Refresh your bag and try again."); }
        catch (SqlException ex) when (ex.Number == 1205) { throw new StoreException("Another checkout updated these items. Please submit again with the same checkout page."); }
    }
    public async Task<Order> RetryPaymentAsync(string userId, RetryPaymentVm model, CancellationToken ct = default)
    {
        if (model.IdempotencyKey == Guid.Empty) throw new StoreException("Refresh the payment page.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.Orders.Include(x => x.Items).ThenInclude(x => x.Product)
            .Include(x => x.Payments).Include(x => x.Reservations).AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == model.OrderId && x.UserId == userId, ct) ?? throw new StoreException("Order not found.");
        if (order.Payments.Any(x => x.IdempotencyKey == model.IdempotencyKey)) return order;
        if (order.Status != OrderStatus.PendingPayment || order.CancellationRequested) throw new StoreException("This order is not awaiting payment.");
        foreach (var line in order.Items) CartRules.ValidateQuantity(line.Quantity, line.Product.AvailableStock, line.Product.IsActive);
        var decision = await gateway.ChargeAsync(model.Payment, order.Total, model.IdempotencyKey, ct);
        var payment = NewPayment(order.Id, model.IdempotencyKey, order.Total, decision); order.Payments.Add(payment);
        if (decision.Succeeded)
        {
            order.Status = OrderStatus.Paid;
            foreach (var line in order.Items)
            {
                line.Product.ReservedQuantity += line.Quantity; line.Product.Popularity += line.Quantity;
                var reservation = order.Reservations.SingleOrDefault(x => x.ProductId == line.ProductId);
                if (reservation is null) order.Reservations.Add(new StockReservation { ProductId = line.ProductId, Quantity = line.Quantity });
                else { reservation.IsActive = true; reservation.Quantity = line.Quantity; }
            }
        }
        order.UpdatedAtUtc = DateTimeOffset.UtcNow;
        db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, Status = order.Status,
            Note = decision.Succeeded ? "Test payment succeeded on retry." : decision.FailureReason ?? "Payment declined." });
        QueuePayment(order, payment);
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return order;
    }
    public async Task CancelAsync(string userId, Guid orderId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.Orders.Include(x => x.Reservations).ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, ct) ?? throw new StoreException("Order not found.");
        if (!OrderStateRules.CanCancel(order)) throw new StoreException("This order can no longer be cancelled, or a request is already pending.");
        if (order.Status == OrderStatus.PendingPayment)
        {
            order.Status = OrderStatus.Cancelled; ReleaseReservations(order);
            events.Queue(new OrderCancelledMessage { OrderId = order.Id, CorrelationId = order.Id });
            db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, Status = order.Status, Note = "Unpaid order cancelled by customer." });
        }
        else
        {
            order.CancellationRequested = true;
            events.Queue(new OrderCancellationRequestedMessage { OrderId = order.Id, CorrelationId = order.Id });
            db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, Status = order.Status, Note = "Cancellation requested. Awaiting warehouse confirmation; fulfilment may already be in progress." });
        }
        order.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
    }
    private async Task<AddressSnapshot> ResolveAddressAsync(string userId, CheckoutVm model, CancellationToken ct)
    {
        if (model.AddressId.HasValue)
        {
            var saved = await db.Addresses.SingleOrDefaultAsync(x => x.Id == model.AddressId && x.UserId == userId, ct)
                ?? throw new StoreException("Select one of your own shipping addresses.");
            return new(saved.Recipient, saved.Phone, saved.Line1, saved.Line2, saved.City, saved.Region, saved.PostalCode, saved.Country);
        }
        if (new[] { model.Recipient, model.Phone, model.Line1, model.City, model.Region, model.Country }.Any(string.IsNullOrWhiteSpace))
            throw new StoreException("Complete the shipping address.");
        if (model.SaveAddress)
        {
            var hasAddress = await db.Addresses.AnyAsync(x => x.UserId == userId, ct);
            db.Addresses.Add(new Address { UserId = userId, Recipient = model.Recipient.Trim(), Phone = model.Phone.Trim(),
                Line1 = model.Line1.Trim(), Line2 = model.Line2?.Trim(), City = model.City.Trim(), Region = model.Region.Trim(),
                PostalCode = (model.PostalCode?.Trim() ?? ""), Country = model.Country.Trim(), IsDefault = !hasAddress });
        }
        return new(model.Recipient.Trim(), model.Phone.Trim(), model.Line1.Trim(), model.Line2?.Trim(), model.City.Trim(), model.Region.Trim(), (model.PostalCode?.Trim() ?? ""), model.Country.Trim());
    }
    private static Payment NewPayment(Guid orderId, Guid key, decimal amount, PaymentDecision decision) => new()
    {
        OrderId = orderId, IdempotencyKey = key, Amount = amount,
        Status = decision.Succeeded ? PaymentStatus.Succeeded : PaymentStatus.Declined,
        TransactionId = decision.TransactionId, Last4 = decision.Last4, Brand = decision.Brand, FailureReason = decision.FailureReason
    };
    private void QueuePayment(Order order, Payment payment) => events.Queue(new PaymentResultMessage
    {
        CorrelationId = order.Id, OrderId = order.Id, PaymentId = payment.Id, Status = payment.Status.ToString(),
        Amount = payment.Amount, Currency = order.Currency, TransactionId = payment.TransactionId, FailureReason = payment.FailureReason
    });
    internal static void ReleaseReservations(Order order)
    {
        foreach (var reservation in order.Reservations.Where(x => x.IsActive))
        { reservation.Product.ReservedQuantity = Math.Max(0, reservation.Product.ReservedQuantity - reservation.Quantity); reservation.IsActive = false; }
    }
    private static bool IsUniqueViolation(DbUpdateException ex) => ex.InnerException is SqlException { Number: 2601 or 2627 };
}
