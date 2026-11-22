namespace OnlineStore.Web.Controllers;
public sealed class CartController(ICartService cart) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct) => View(await cart.GetAsync(ct: ct));
    [HttpGet] public async Task<IActionResult> Summary(CancellationToken ct) => Json(await cart.GetAsync(ct: ct));
    [HttpPost] public async Task<IActionResult> Add(CartChangeVm model, CancellationToken ct)
        => await ChangeAsync(model, () => cart.AddAsync(model.ProductId, model.Quantity, ct), "Added to your bag.", ct);
    [HttpPost] public async Task<IActionResult> Update(CartChangeVm model, CancellationToken ct)
        => await ChangeAsync(model, () => cart.UpdateAsync(model.ProductId, model.Quantity, ct), "Bag updated.", ct);
    [HttpPost] public async Task<IActionResult> Remove(Guid productId, CancellationToken ct)
    {
        await cart.RemoveAsync(productId, ct); return await ResultAsync("Item removed.", null, ct);
    }
    [HttpPost] public async Task<IActionResult> Clear(CancellationToken ct)
    {
        await cart.ClearAsync(ct); return await ResultAsync("Your bag is now empty.", null, ct);
    }
    private async Task<IActionResult> ChangeAsync(CartChangeVm model, Func<Task> change, string message, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(new { message = "Choose a valid product and quantity." });
        try { await change(); return await ResultAsync(message, model.ReturnUrl, ct); }
        catch (StoreException ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return BadRequest(new { message = ex.Message });
            TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException) { return Conflict(new { message = "The bag changed. Refresh and try again." }); }
    }
    private async Task<IActionResult> ResultAsync(string message, string? returnUrl, CancellationToken ct)
    {
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { message, cart = await cart.GetAsync(ct: ct) });
        TempData["Success"] = message;
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
