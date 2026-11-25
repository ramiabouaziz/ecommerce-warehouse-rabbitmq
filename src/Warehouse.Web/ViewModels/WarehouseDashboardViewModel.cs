using Warehouse.Web.Models;

namespace Warehouse.Web.ViewModels;

public class WarehouseDashboardViewModel
{
    public int TotalProducts { get; set; }

    public int TotalOrders { get; set; }

    public int PendingOrders { get; set; }

    public int LowStockProducts { get; set; }

    public int OutOfStockProducts { get; set; }

    public int TotalStaff { get; set; }

    public int TotalOnHandUnits { get; set; }

    public int TotalReservedUnits { get; set; }

    public int TotalAvailableUnits { get; set; }

    public List<StockMovement> RecentStockMovements { get; set; } = [];
}
