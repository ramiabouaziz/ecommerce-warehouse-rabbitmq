namespace OnlineStore.Web.ViewComponents;
public sealed class CartBadgeViewComponent(ICartService cart, ILogger<CartBadgeViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        try { return Content((await cart.GetAsync()).Count.ToString()); }
        catch (Exception ex) { logger.LogWarning(ex, "Bag badge unavailable."); return Content("0"); }
    }
}
