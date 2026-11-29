using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Web.Services;

namespace Warehouse.Web.Controllers;

[Authorize]
public class InventoryController : Controller
{
    private readonly InventoryService _inventory;

    public InventoryController(InventoryService inventory)
    {
        _inventory = inventory;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var model = await _inventory.GetInventoryPageAsync(search);

        return View(model);
    }
}
