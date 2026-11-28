
using Warehouse.Web.Models;
using Warehouse.Web.Services;

namespace Warehouse.Web.ViewModels;

public class WarehouseReportViewModel
{
    // Inventory summary
    public int TotalProducts { get; set; }
    public int TotalOnHandUnits { get; set; }
    public int TotalReservedUnits { get; set; }
    public int TotalAvailableUnits { get; set; }
    public int LowStockProducts { get; set; }
    public int OutOfStockProducts { get; set; }

    // Order summary
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int ProcessingOrders { get; set; }
    public int ShippedOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public int CancelledOrders { get; set; }

    // Stock movement summary
    public int TotalStockMovements { get; set; }
    public int InboundMovements { get; set; }
    public int OutboundMovements { get; set; }
    public int AdjustmentMovements { get; set; }

    // Chart data
    public List<string> OrderStatusLabels { get; set; } = [];
    public List<int> OrderStatusValues { get; set; } = [];

    public List<string> StockMovementLabels { get; set; } = [];
    public List<int> StockMovementValues { get; set; } = [];

    // AI restock advice (null until the user asks for it)
    public RestockAdviceResult? RestockAdvice { get; set; }

    // Summary tables
    public List<Inventory> InventoryItems { get; set; } = [];
    public List<WarehouseOrder> RecentOrders { get; set; } = [];
    public List<StockMovement> RecentStockMovements { get; set; } = [];
}
