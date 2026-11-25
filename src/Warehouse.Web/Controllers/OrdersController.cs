using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.Services;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly WarehouseDbContext _context;
    private readonly OrderFulfilmentService _fulfilment;

    public OrdersController(
        WarehouseDbContext context,
        OrderFulfilmentService fulfilment)
    {
        _context = context;
        _fulfilment = fulfilment;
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

            // "Processing" on the screens now means Accepted or Packing.
            ProcessingOrders = orders.Count(o =>
                o.Status == "Accepted" || o.Status == "Packing"),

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
        var result = model.Status switch
        {
            "Accepted" => await _fulfilment.AcceptAsync(model.OrderId),
            "Packing" => await _fulfilment.StartPackingAsync(model.OrderId),
            "Shipped" => await _fulfilment.ShipAsync(model.OrderId, model.TrackingNumber),
            "Delivered" => await _fulfilment.DeliverAsync(model.OrderId),
            _ => new FulfilmentResult(false, "This order status transition is not allowed.")
        };

        TempData[result.Success ? "Success" : "Error"] = result.Message;

        return RedirectToAction(nameof(Details), new { id = model.OrderId });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        RejectOrderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a valid rejection reason.";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

        var result = await _fulfilment.RejectAsync(model.OrderId, model.Reason);

        TempData[result.Success ? "Success" : "Error"] = result.Message;

        return RedirectToAction(nameof(Details), new { id = model.OrderId });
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

        var result = await _fulfilment.CancelAsync(model.OrderId, model.CancellationReason);

        TempData[result.Success ? "Success" : "Error"] = result.Message;

        return RedirectToAction(nameof(Details), new { id = model.OrderId });
    }

}
