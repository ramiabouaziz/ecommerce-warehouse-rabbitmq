namespace OnlineStore.Web.Controllers;
[Authorize(Roles = "Customer")]
public sealed class WishlistController(IWishlistService wishlist) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct) => View(await wishlist.ListAsync(UserId, ct));
    [HttpPost] public async Task<IActionResult> Toggle(Guid productId, string? returnUrl, CancellationToken ct)
    {
        try { var added = await wishlist.ToggleAsync(UserId, productId, ct); TempData["Success"] = added ? "Saved to your wishlist." : "Removed from your wishlist."; }
        catch (StoreException ex) { TempData["Error"] = ex.Message; }
        return returnUrl is not null && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
