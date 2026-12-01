using System.Diagnostics;
using OnlineStore.Web.Repositories;
namespace OnlineStore.Web.Controllers;
public sealed class HomeController(IProductRepository products) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct)
        => View(new HomeVm(await products.FeaturedAsync(ct), await products.RecentAsync(ct), await products.BestSellersAsync(ct), await products.CategoriesAsync(ct)));
    [HttpGet] public IActionResult About() => View();
    [HttpGet] public IActionResult Privacy() => View();
    [HttpGet] public IActionResult Terms() => View();
    [HttpGet] public IActionResult Help() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]
    public IActionResult Error() => View("Error", new ErrorVm(500, "Something went wrong.", "Your request could not be completed. Try again, or check the application log using the reference below.", Activity.Current?.Id ?? HttpContext.TraceIdentifier));
    [IgnoreAntiforgeryToken]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View("Error", new ErrorVm(code, code == 404 ? "This page took a detour." : code == 403 ? "This page is not available to your account." : "We couldn't complete that request.",
            code == 404 ? "The page may have moved, but there is still plenty to discover." : "Return to the store and try again."));
    }
}
