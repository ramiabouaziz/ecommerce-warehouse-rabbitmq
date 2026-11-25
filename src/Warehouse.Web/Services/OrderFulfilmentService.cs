using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Warehouse.Web.Data;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;

namespace Warehouse.Web.Services;

public record FulfilmentResult(bool Success, string Message);

// The warehouse's decisions about an order. Every decision changes the order, the stock
// and the outbox in one SaveChanges, so the store is always told about what really happened.
public class OrderFulfilmentService
{
    private readonly WarehouseDbContext _db;
    private readonly OutboxStager _outbox;

    public OrderFulfilmentService(WarehouseDbContext db, OutboxStager outbox)
    {
        _db = db;
        _outbox = outbox;
    }

    public async Task<FulfilmentResult> AcceptAsync(int orderId, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status != "Pending")
            return Fail("Only a Pending order can be accepted.");

        if (order.PaymentStatus != "Succeeded")
            return Fail("The payment has not succeeded, so this order cannot be fulfilled.");

        // First check that everything can be reserved, then change anything.
        var plan = new List<(Inventory Inventory, int Quantity)>();

        foreach (var group in order.Items.GroupBy(i => i.ClientProductId))
        {
            var quantity = group.Sum(i => i.Quantity);
            var name = group.First().ProductName;

            var inventory = await _db.Inventories
                .Include(i => i.WarehouseProduct)
                .FirstOrDefaultAsync(i => i.WarehouseProduct.ClientProductId == group.Key, ct);

            if (inventory == null)
                return Fail($"{name} is not in the warehouse catalogue.");

            if (inventory.AvailableQuantity < quantity)
                return Fail($"Not enough stock for {name}: needs {quantity}, available {inventory.AvailableQuantity}. " +
                            "Reject the order or receive more stock.");

            plan.Add((inventory, quantity));
        }

        foreach (var (inventory, quantity) in plan)
        {
            inventory.ReservedQuantity += quantity;
            inventory.LastUpdatedUtc = DateTime.UtcNow;

            _db.OrderStockReservations.Add(new OrderStockReservation
            {
                WarehouseOrderId = order.Id,
                WarehouseProductId = inventory.WarehouseProductId,
                Quantity = quantity
            });

            _db.StockMovements.Add(new StockMovement
            {
                WarehouseProductId = inventory.WarehouseProductId,
                WarehouseOrderId = order.Id,
                MovementType = "Reservation",
                Quantity = quantity,
                Reason = $"Reserved for order {order.OrderNumber}",
                Reference = order.OrderNumber
            });

            // The new available quantity already accounts for this order.
            StageStock(inventory, order.ClientOrderId);
        }

        StageStatus(order, "Accepted");

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} accepted and its stock reserved.");
    }

    public async Task<FulfilmentResult> StartPackingAsync(int orderId, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status != "Accepted")
            return Fail("Only an Accepted order can move to Packing.");

        StageStatus(order, "Packing");

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} is now being packed.");
    }

    public async Task<FulfilmentResult> ShipAsync(int orderId, string? trackingNumber, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status != "Packing")
            return Fail("Only an order that is being packed can be shipped.");

        if (string.IsNullOrWhiteSpace(trackingNumber))
            return Fail("A tracking number is required before shipping.");

        var reservations = await ActiveReservationsAsync(order.Id, ct);

        // Shipping takes the goods out of the building: on-hand and reserved both go down,
        // so the available quantity stays the same and no stock message is needed.
        foreach (var reservation in reservations)
        {
            var inventory = await _db.Inventories
                .FirstAsync(i => i.WarehouseProductId == reservation.WarehouseProductId, ct);

            var quantity = reservation.RemainingQuantity;

            if (inventory.ReservedQuantity < quantity || inventory.OnHandQuantity < quantity)
                return Fail("Shipping could not be completed because the stock records are inconsistent.");

            inventory.OnHandQuantity -= quantity;
            inventory.ReservedQuantity -= quantity;
            inventory.LastUpdatedUtc = DateTime.UtcNow;

            reservation.ReleasedQuantity = reservation.Quantity;
            reservation.ReleasedAtUtc = DateTime.UtcNow;

            _db.StockMovements.Add(new StockMovement
            {
                WarehouseProductId = inventory.WarehouseProductId,
                WarehouseOrderId = order.Id,
                MovementType = "Outbound",
                Quantity = -quantity,
                Reason = $"Shipped with order {order.OrderNumber}",
                Reference = order.OrderNumber
            });
        }

        order.TrackingNumber = trackingNumber.Trim();
        StageStatus(order, "Shipped", trackingNumber: order.TrackingNumber);

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} marked as shipped.");
    }

    public async Task<FulfilmentResult> DeliverAsync(int orderId, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status != "Shipped")
            return Fail("Only a Shipped order can be marked as delivered.");

        StageStatus(order, "Delivered");

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} marked as delivered.");
    }

    public async Task<FulfilmentResult> RejectAsync(int orderId, string reason, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status != "Pending")
            return Fail("Only a Pending order can be rejected.");

        if (string.IsNullOrWhiteSpace(reason))
            return Fail("A rejection reason is required.");

        order.CancellationReason = reason.Trim();
        StageStatus(order, "Rejected", reason: order.CancellationReason);

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} rejected.");
    }

    public async Task<FulfilmentResult> CancelAsync(int orderId, string reason, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order == null) return Fail("Order not found.");

        if (order.Status is not ("Pending" or "Accepted" or "Packing"))
            return Fail("Only Pending, Accepted or Packing orders can be cancelled.");

        if (string.IsNullOrWhiteSpace(reason))
            return Fail("A cancellation reason is required.");

        var reservations = await ActiveReservationsAsync(order.Id, ct);

        foreach (var reservation in reservations)
        {
            var inventory = await _db.Inventories
                .Include(i => i.WarehouseProduct)
                .FirstAsync(i => i.WarehouseProductId == reservation.WarehouseProductId, ct);

            var quantity = reservation.RemainingQuantity;

            if (inventory.ReservedQuantity < quantity)
                return Fail("Cancellation could not be completed because the reserved stock records are inconsistent.");

            inventory.ReservedQuantity -= quantity;
            inventory.LastUpdatedUtc = DateTime.UtcNow;

            reservation.ReleasedQuantity = reservation.Quantity;
            reservation.ReleasedAtUtc = DateTime.UtcNow;

            _db.StockMovements.Add(new StockMovement
            {
                WarehouseProductId = inventory.WarehouseProductId,
                WarehouseOrderId = order.Id,
                MovementType = "Release",
                Quantity = quantity,
                Reason = $"Released: order {order.OrderNumber} cancelled",
                Reference = order.OrderNumber
            });

            // The released units are available again, so the store must hear the new number.
            StageStock(inventory);
        }

        order.CancellationReason = reason.Trim();
        StageStatus(order, "Cancelled", reason: order.CancellationReason);

        await _db.SaveChangesAsync(ct);
        return Ok($"Order {order.OrderNumber} cancelled.");
    }

    private Task<WarehouseOrder?> LoadOrderAsync(int orderId, CancellationToken ct) =>
        _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);

    private Task<List<OrderStockReservation>> ActiveReservationsAsync(int orderId, CancellationToken ct) =>
        _db.OrderStockReservations
            .Where(r => r.WarehouseOrderId == orderId && r.ReleasedQuantity < r.Quantity)
            .ToListAsync(ct);

    // Changes the order status and stages the message for the store. The sequence number
    // goes up by one every time, which is how the store ignores old or repeated updates.
    private void StageStatus(WarehouseOrder order, string status, string? reason = null, string? trackingNumber = null)
    {
        order.Status = status;
        order.WarehouseSequence++;
        order.UpdatedAtUtc = DateTime.UtcNow;

        _outbox.Stage(new OrderStatusChangedMessage
        {
            CorrelationId = order.ClientOrderId,
            OrderId = order.ClientOrderId,
            NewStatus = status,
            Reason = reason,
            TrackingNumber = trackingNumber,
            WarehouseSequence = order.WarehouseSequence
        });
    }

    // Stock messages carry the absolute available quantity and a rising version.
    private void StageStock(Inventory inventory, params Guid[] coveredOrderIds)
    {
        inventory.StockVersion = Math.Max(inventory.StockVersion, 1) + 1;

        var productId = inventory.WarehouseProduct.ClientProductId;

        _outbox.Stage(new StockChangedMessage
        {
            CorrelationId = productId,
            ProductId = productId,
            AvailableQuantity = inventory.AvailableQuantity,
            StockVersion = inventory.StockVersion,
            CoveredOrderIds = coveredOrderIds
        });
    }

    private static FulfilmentResult Ok(string message) => new(true, message);

    private static FulfilmentResult Fail(string message) => new(false, message);
}
