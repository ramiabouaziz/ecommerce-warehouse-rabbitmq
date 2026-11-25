
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly WarehouseDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public HomeController(
        WarehouseDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var model = new WarehouseDashboardViewModel
        {
            TotalProducts = await _context.Products.CountAsync(),

            TotalOrders = await _context.Orders.CountAsync(),

            PendingOrders = await _context.Orders.CountAsync(
                o => o.Status == "Pending"),

            LowStockProducts = await _context.Inventories.CountAsync(
                i => i.OnHandQuantity - i.ReservedQuantity > 0 &&
                     i.OnHandQuantity - i.ReservedQuantity <= 5),

            OutOfStockProducts = await _context.Inventories.CountAsync(
                i => i.OnHandQuantity - i.ReservedQuantity <= 0),

            TotalStaff = (await _userManager.GetUsersInRoleAsync("Staff")).Count,

            TotalOnHandUnits = await _context.Inventories
                .SumAsync(i => (int?)i.OnHandQuantity) ?? 0,

            TotalReservedUnits = await _context.Inventories
                .SumAsync(i => (int?)i.ReservedQuantity) ?? 0,

            TotalAvailableUnits = await _context.Inventories
                .SumAsync(i => (int?)(i.OnHandQuantity - i.ReservedQuantity)) ?? 0,

            RecentStockMovements = await _context.StockMovements
                .Include(m => m.WarehouseProduct)
                .AsNoTracking()
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }
}
