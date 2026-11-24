
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly WarehouseDbContext _context;

    public OrdersController(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? status)
    {
        var query = _context.Orders
            .Include(o => o.Items)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(o =>
                o.OrderNumber.Contains(search) ||
                o.CustomerName.Contains(search) ||
                o.CustomerEmail.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        var model = new OrderListViewModel
        {
            Orders = orders,
            Search = search,
            Status = status,
            TotalOrders = orders.Count,
            PendingOrders = orders.Count(o => o.Status == "Pending"),
            ProcessingOrders = orders.Count(o => o.Status == "Processing"),
            ShippedOrders = orders.Count(o => o.Status == "Shipped"),
            DeliveredOrders = orders.Count(o => o.Status == "Delivered"),
            CancelledOrders = orders.Count(o => o.Status == "Cancelled")
        };

        return View(model);
    }


    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        UpdateOrderStatusViewModel model)
    {
        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == model.OrderId);

        if (order == null)
        {
            return NotFound();
        }

        var allowedTransitions = new Dictionary<string, string>
    {
        { "Pending", "Processing" },
        { "Processing", "Shipped" },
        { "Shipped", "Delivered" }
    };

        if (!allowedTransitions.TryGetValue(order.Status, out var nextStatus)
            || model.Status != nextStatus)
        {
            TempData["Error"] = "This order status transition is not allowed.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        if (model.Status == "Shipped"
            && string.IsNullOrWhiteSpace(model.TrackingNumber))
        {
            TempData["Error"] = "A tracking number is required before shipping.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        order.Status = model.Status;

        if (model.Status == "Shipped")
        {
            order.TrackingNumber = model.TrackingNumber?.Trim();
        }

        order.UpdatedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Order {order.OrderNumber} updated to {order.Status}.";

        return RedirectToAction(nameof(Details), new { id = order.Id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        CancelOrderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a valid cancellation reason.";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == model.OrderId);

        if (order == null)
        {
            return NotFound();
        }

        if (order.Status != "Pending" && order.Status != "Processing")
        {
            TempData["Error"] =
                "Only Pending or Processing orders can be cancelled.";

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var reservations = await _context.OrderStockReservations
            .Where(r => r.WarehouseOrderId == order.Id &&
                        r.ReleasedQuantity < r.Quantity)
            .ToListAsync();

        foreach (var reservation in reservations)
        {
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i =>
                    i.WarehouseProductId == reservation.WarehouseProductId);

            var remainingQuantity = reservation.RemainingQuantity;

            if (inventory == null ||
                inventory.ReservedQuantity < remainingQuantity)
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    "Cancellation could not be completed because the reserved stock information is inconsistent.";

                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            inventory.ReservedQuantity -= remainingQuantity;
            inventory.LastUpdatedUtc = DateTime.UtcNow;

            reservation.ReleasedQuantity = reservation.Quantity;
            reservation.ReleasedAtUtc = DateTime.UtcNow;
        }

        order.Status = "Cancelled";
        order.CancellationReason = model.CancellationReason.Trim();
        order.UpdatedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] =
            $"Order {order.OrderNumber} was cancelled successfully.";

        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

}
