using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Web.Services;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly OrderQueryService _orders;
    private readonly OrderFulfilmentService _fulfilment;

    public OrdersController(
        OrderQueryService orders,
        OrderFulfilmentService fulfilment)
    {
        _orders = orders;
        _fulfilment = fulfilment;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? status)
    {
        var model = await _orders.GetListAsync(search, status);

        return View(model);
    }


    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.GetAsync(id);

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
        // Enforce the shared tracking-number limit before changing fulfilment state.
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a valid order status and a tracking number of at most 100 characters.";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
        }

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
