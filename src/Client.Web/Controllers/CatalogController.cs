using OnlineStore.Web.Repositories;
namespace OnlineStore.Web.Controllers;
public sealed class CatalogController(IProductRepository products, IWishlistService wishlist) : Controller
{
    [HttpGet] public async Task<IActionResult> Index([FromQuery] CatalogQuery query, CancellationToken ct)
    {
        if (!ModelState.IsValid) { query.Q = query.Q?[..Math.Min(query.Q.Length, 100)]; query.MinPrice = null; query.MaxPrice = null; }
        return View(new CatalogVm(query, await products.SearchAsync(query, ct), await products.CategoriesAsync(ct), await products.BrandsAsync(ct)));
    }
    [HttpGet("products/{slug}")] public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var product = await products.GetBySlugAsync(slug, ct); if (product is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(new ProductDetailsVm(product, await products.RelatedAsync(product.CategoryId, product.Id, ct), userId is not null && await wishlist.ContainsAsync(userId, product.Id, ct)));
    }
    [HttpGet] public async Task<IActionResult> Suggestions(string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2 || q.Length > 100) return Json(Array.Empty<object>());
        var items = await products.SuggestAsync(q.Trim(), ct);
        return Json(items.Select(x => new { x.Name, x.Slug, x.ImageUrl, x.Price, url = Url.Action(nameof(Details), new { slug = x.Slug }) }));
    }
}
