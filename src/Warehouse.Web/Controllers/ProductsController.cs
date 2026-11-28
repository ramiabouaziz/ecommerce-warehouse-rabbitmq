using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Web.Services;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

// The controller only handles the web side: read the request, call the service,
// choose which view or redirect to return. No database code lives here.
[Authorize]
public class ProductsController : Controller
{
    private readonly ProductService _products;

    public ProductsController(ProductService products)
    {
        _products = products;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var model = await _products.GetCatalogPageAsync(search, page);

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _products.GetAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        return View(product);
    }

    // ---- Create, edit, activate: Admin and Manager only ----

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel();
        await _products.FillCategoriesAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _products.CreateAsync(model);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Product created and sent to the store.";

                return RedirectToAction(nameof(Details), new { id = result.Product!.Id });
            }

            ModelState.AddModelError(result.Field!, result.Error!);
        }

        await _products.FillCategoriesAsync(model);

        return View(model);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _products.GetFormAsync(id);

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        // The SKU cannot be edited, so whatever the form sent for it is ignored.
        model.Id = id;
        ModelState.Remove(nameof(model.Sku));

        if (ModelState.IsValid)
        {
            var result = await _products.UpdateAsync(id, model);

            if (result == null)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Product updated and sent to the store.";

                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(result.Field!, result.Error!);
        }

        // Show the real SKU again when the form is redisplayed.
        var current = await _products.GetAsync(id);

        if (current == null)
        {
            return NotFound();
        }

        model.Sku = current.Sku;
        await _products.FillCategoriesAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        if (!await _products.SetActiveAsync(id, active))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = active
            ? "Product activated and sent to the store."
            : "Product deactivated and sent to the store.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
