using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using OnlineStore.Web.Repositories;
namespace OnlineStore.Web.Controllers;
[Authorize(Roles = "Customer")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CheckoutController(ICartService cart, IAddressService addresses, IOrderService orders,
    IOrderRepository repository, UserManager<ApplicationUser> users, IStoreEmailSender email,
    ILogger<CheckoutController> logger) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = new CheckoutVm(); await FillAsync(model, ct);
        if (model.Cart.Lines.Count == 0) return RedirectToAction("Index", "Cart");
        var user = await users.GetUserAsync(User);
        model.Recipient = user?.FullName ?? ""; model.Phone = user?.PhoneNumber ?? "";
        model.AddressId = model.Addresses.FirstOrDefault(x => x.IsDefault)?.Id;
        return View(model);
    }
    [HttpGet] public async Task<IActionResult> Quote(ShippingMethod method, CancellationToken ct)
    { if (!ModelState.IsValid || !Enum.IsDefined(method)) return BadRequest(); return Json((await cart.GetAsync(method, ct)).Totals); }
    [HttpPost, EnableRateLimiting("checkout")] public async Task<IActionResult> Place(CheckoutVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) { ScrubCard(model.Payment); await FillAsync(model, ct); return View("Index", model); }
        try
        {
            var order = await orders.CheckoutAsync(UserId, model, ct);
            await ConfirmationEmailAsync(order, ct);
            return RedirectToAction(nameof(Result), new { id = order.Id });
        }
        catch (StoreException ex)
        { ModelState.AddModelError("", ex.Message); ScrubCard(model.Payment); await FillAsync(model, ct); return View("Index", model); }
    }
    [HttpGet] public async Task<IActionResult> Result(Guid id, CancellationToken ct)
    { var order = await repository.OwnedAsync(id, UserId, ct); return order is null ? NotFound() : View(order); }
    [HttpGet] public async Task<IActionResult> Retry(Guid id, CancellationToken ct)
    {
        var order = await repository.OwnedAsync(id, UserId, ct); if (order is null) return NotFound();
        if (order.Status != OrderStatus.PendingPayment) return RedirectToAction("Details", "Orders", new { id });
        return View(new RetryPaymentVm { OrderId = id, Order = order });
    }
    [HttpPost, EnableRateLimiting("checkout")] public async Task<IActionResult> Retry(RetryPaymentVm model, CancellationToken ct)
    {
        var order = await repository.OwnedAsync(model.OrderId, UserId, ct); if (order is null) return NotFound();
        model.Order = order;
        if (!ModelState.IsValid) { ScrubCard(model.Payment); return View(model); }
        try { var updated = await orders.RetryPaymentAsync(UserId, model, ct); await ConfirmationEmailAsync(updated, ct); return RedirectToAction(nameof(Result), new { id = updated.Id }); }
        catch (StoreException ex) { ModelState.AddModelError("", ex.Message); ScrubCard(model.Payment); return View(model); }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Concurrent payment retry for {OrderId}.", model.OrderId);
            TempData["Error"] = "Another request changed this order. Check its current payment status before retrying.";
            return RedirectToAction("Details", "Orders", new { id = model.OrderId });
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 1205)
        {
            TempData["Error"] = "Another request updated this order. Review its status, then retry if it is still unpaid.";
            return RedirectToAction("Details", "Orders", new { id = model.OrderId });
        }
    }
    private async Task FillAsync(CheckoutVm model, CancellationToken ct)
    {
        model.Cart = await cart.GetAsync(Enum.IsDefined(model.ShippingMethod) ? model.ShippingMethod : ShippingMethod.Standard, ct);
        model.Addresses = await addresses.ListAsync(UserId, ct);
    }
    private void ScrubCard(PaymentInput input)
    {
        input.CardNumber = ""; input.Cvv = "";
        ModelState.SetModelValue("Payment.CardNumber", "", ""); ModelState.SetModelValue("Payment.Cvv", "", "");
    }
    private async Task ConfirmationEmailAsync(Order order, CancellationToken ct)
    {
        try
        {
            var user = await users.GetUserAsync(User);
            var link = Url.Action("Details", "Orders", new { id = order.Id }, Request.Scheme);
            await email.SendAsync(user!.Email!, $"NOVA · {order.Number}",
                $"Hello {user.FullName},\n\nYour order {order.Number} has been recorded.\nTotal: {Money.Format(order.Total)} {order.Currency}\nStatus: {OrderStateRules.Label(order.Status)}\n\nTrack your order: {link}\n\nAcademic demonstration: no real payment was processed.", ct);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Order {OrderId} is saved but confirmation email could not be sent.", order.Id); }
    }
}
