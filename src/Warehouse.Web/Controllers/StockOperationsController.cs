using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Web.Services;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class StockOperationsController : Controller
{
    private readonly InventoryService _inventory;

    public StockOperationsController(InventoryService inventory)
    {
        _inventory = inventory;
    }

    [HttpGet]
    public async Task<IActionResult> Receive(int? productId)
    {
        var model = new StockUpdateViewModel
        {
            WarehouseProductId = productId ?? 0,
            Operation = "Inbound",
            AdjustmentDirection = "Increase"
        };

        await _inventory.FillProductsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(StockUpdateViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _inventory.ApplyAsync(model);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Stock operation completed successfully.";

                return RedirectToAction("Index", "Inventory");
            }

            ModelState.AddModelError(result.Field, result.Error);
        }

        await _inventory.FillProductsAsync(model);

        return View(model);
    }
}
