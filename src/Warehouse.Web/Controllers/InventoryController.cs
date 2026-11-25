
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class InventoryController : Controller
{
    private readonly WarehouseDbContext _context;

    public InventoryController(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Inventories
            .Include(i => i.WarehouseProduct)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(i =>
                i.WarehouseProduct.Name.Contains(search) ||
                i.WarehouseProduct.Sku.Contains(search) ||
                i.WarehouseProduct.Brand.Contains(search) ||
                i.WarehouseProduct.CategoryName.Contains(search));
        }

        var inventories = await query
            .OrderBy(i => i.WarehouseProduct.Name)
            .ToListAsync();

        var model = new InventoryListViewModel
        {
            Inventories = inventories,
            Search = search,
            TotalProducts = inventories.Count,
            LowStockProducts = inventories.Count(i =>
                i.AvailableQuantity > 0 &&
                i.AvailableQuantity <= 5),
            OutOfStockProducts = inventories.Count(i =>
                i.AvailableQuantity <= 0),
            TotalOnHand = inventories.Sum(i => i.OnHandQuantity),
            TotalReserved = inventories.Sum(i => i.ReservedQuantity),
            TotalAvailable = inventories.Sum(i => i.AvailableQuantity)
        };

        return View(model);
    }
}
