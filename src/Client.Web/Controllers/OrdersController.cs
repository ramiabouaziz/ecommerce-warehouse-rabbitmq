using OnlineStore.Web.Repositories;
namespace OnlineStore.Web.Controllers;
[Authorize(Roles = "Customer")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OrdersController(IOrderRepository repository, IOrderService service) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet] public async Task<IActionResult> Index(string? status, int page = 1, CancellationToken ct = default)
        => View(new OrderListVm(await repository.ListAsync(UserId, status, page, ct), status));
    [HttpGet] public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    { var order = await repository.OwnedAsync(id, UserId, ct); return order is null ? NotFound() : View(order); }
    [HttpGet] public async Task<IActionResult> Live(Guid id, CancellationToken ct)
    { var order = await repository.OwnedAsync(id, UserId, ct); return order is null ? NotFound() : PartialView("_OrderLive", order); }
    [HttpGet] public async Task<IActionResult> Receipt(Guid id, CancellationToken ct)
    { var order = await repository.OwnedAsync(id, UserId, ct); return order is null ? NotFound() : View(order); }
    [HttpPost] public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        try { await service.CancelAsync(UserId, id, ct); TempData["Success"] = "Your cancellation has been recorded. Paid orders await warehouse confirmation."; }
        catch (StoreException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
