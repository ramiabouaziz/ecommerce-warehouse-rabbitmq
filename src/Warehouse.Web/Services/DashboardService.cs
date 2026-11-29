using Microsoft.AspNetCore.Identity;
using Warehouse.Web.Repositories;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Services;

// Gathers the numbers shown on the dashboard from the repositories.
public class DashboardService
{
    private readonly IProductRepository _products;
    private readonly IOrderRepository _orders;
    private readonly IInventoryRepository _inventory;
    private readonly UserManager<IdentityUser> _userManager;

    public DashboardService(
        IProductRepository products,
        IOrderRepository orders,
        IInventoryRepository inventory,
        UserManager<IdentityUser> userManager)
    {
        _products = products;
        _orders = orders;
        _inventory = inventory;
        _userManager = userManager;
    }

    public async Task<WarehouseDashboardViewModel> GetAsync()
    {
        var totals = await _inventory.GetTotalsAsync();

        return new WarehouseDashboardViewModel
        {
            TotalProducts = await _products.CountAsync(),
            TotalOrders = await _orders.CountAsync(),
            PendingOrders = await _orders.CountAsync("Pending"),
            LowStockProducts = await _inventory.CountLowStockAsync(),
            OutOfStockProducts = await _inventory.CountOutOfStockAsync(),
            TotalStaff = (await _userManager.GetUsersInRoleAsync("Staff")).Count,
            TotalOnHandUnits = totals.OnHand,
            TotalReservedUnits = totals.Reserved,
            TotalAvailableUnits = totals.Available,
            RecentStockMovements = await _inventory.GetRecentMovementsAsync(5)
        };
    }
}
