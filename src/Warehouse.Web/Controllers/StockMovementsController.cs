using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Web.Services;

namespace Warehouse.Web.Controllers;

[Authorize]
public class StockMovementsController : Controller
{
    private readonly InventoryService _inventory;

    public StockMovementsController(InventoryService inventory)
    {
        _inventory = inventory;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? movementType,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var model = await _inventory.GetMovementsPageAsync(
            search, movementType, fromDate, toDate);

        return View(model);
    }
}
