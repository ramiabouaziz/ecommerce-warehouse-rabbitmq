namespace OnlineStore.Web.Controllers;
/// <summary>Loopback + Development + authenticated owner only. Not warehouse infrastructure.</summary>
[Authorize(Roles = "Customer")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class DevController(DevelopmentAccess access, StoreDbContext db, IOrderStatusUpdateHandler handler,
    ICatalogUpdateHandler catalog) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (!access.Allowed) return NotFound();
        var orders = await db.Orders.AsNoTracking().Where(x => x.UserId == UserId).Include(x => x.Payments).OrderByDescending(x => x.CreatedAtUtc).Take(30).ToListAsync(ct);
        var ids = orders.Select(x => x.Id).ToList();
        return View(new SimulatorVm(orders, await db.OutboxMessages.CountAsync(x => ids.Contains(x.CorrelationId) && x.State == OutboxState.Pending, ct)));
    }
    [HttpPost] public async Task<IActionResult> Apply(SimulateStatusVm model, CancellationToken ct)
    {
        if (!access.Allowed) return NotFound();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == model.OrderId && x.UserId == UserId, ct);
        if (order is null) return NotFound();
        if (!ModelState.IsValid) { TempData["Error"] = "Complete the status fields."; return RedirectToAction(nameof(Index)); }
        if (model.Status is not ("Accepted" or "Rejected" or "Packing" or "Shipped" or "Delivered" or "Cancelled")) return BadRequest();
        try
        {
            var result = await handler.ApplyAsync(new OrderStatusChangedMessage
            {
                OrderId = order.Id, CorrelationId = order.Id, NewStatus = model.Status, Reason = model.Reason,
                TrackingNumber = model.TrackingNumber, WarehouseSequence = order.WarehouseSequence + 1
            }, ct);
            if (model.Status is "Accepted" or "Packing" or "Shipped" or "Delivered")
            {
                // The simulator emits the same separate absolute-stock messages the warehouse must emit.
                var reservations = await db.StockReservations.AsNoTracking().Include(x => x.Product)
                    .Where(x => x.OrderId == order.Id && x.IsActive).ToListAsync(ct);
                foreach (var r in reservations)
                    await catalog.ApplyStockAsync(new StockChangedMessage
                    {
                        CorrelationId = r.ProductId, ProductId = r.ProductId, StockVersion = r.Product.StockVersion + 1,
                        AvailableQuantity = Math.Max(0, r.Product.StockQuantity - r.Quantity), CoveredOrderIds = [order.Id]
                    }, ct);
            }
            TempData["Success"] = $"{model.Status}: {result.Outcome}. The customer page has been notified.";
        }
        catch (StoreException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Replay(Guid id, CancellationToken ct)
    {
        if (!access.Allowed) return NotFound();
        var order = await db.Orders.AsNoTracking().Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId, ct);
        if (order is null) return NotFound();
        var last = order.History.Where(x => x.SourceMessageId.HasValue).OrderByDescending(x => x.OccurredAtUtc).FirstOrDefault();
        if (last is null) { TempData["Error"] = "Apply a simulated update before replaying it."; return RedirectToAction(nameof(Index)); }
        var result = await handler.ApplyAsync(new OrderStatusChangedMessage { MessageId = last.SourceMessageId!.Value,
            OrderId = id, CorrelationId = id, NewStatus = order.Status.ToString(), WarehouseSequence = order.WarehouseSequence,
            TrackingNumber = order.TrackingNumber, Reason = order.RejectionReason }, ct);
        TempData["Success"] = $"Replay result: {result.Outcome}. No duplicate history or refund was created.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet] public async Task<IActionResult> Outbox(CancellationToken ct)
    {
        if (!access.Allowed) return NotFound();
        var ids = db.Orders.Where(x => x.UserId == UserId).Select(x => x.Id);
        return View(await db.OutboxMessages.AsNoTracking().Where(x => ids.Contains(x.CorrelationId)).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));
    }
    [HttpGet] public async Task<IActionResult> Emails(CancellationToken ct)
    {
        if (!access.Allowed) return NotFound();
        var email = await db.Users.Where(x => x.Id == UserId).Select(x => x.Email).SingleAsync(ct);
        return View(await db.DevelopmentEmails.AsNoTracking().Where(x => x.Recipient == email).OrderByDescending(x => x.CreatedAtUtc).Take(30).ToListAsync(ct));
    }
}
