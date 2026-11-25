
using Warehouse.Web.Models;

namespace Warehouse.Web.ViewModels;

public class InventoryListViewModel
{
    public List<Inventory> Inventories { get; set; } = [];

    public string? Search { get; set; }

    public int TotalProducts { get; set; }

    public int LowStockProducts { get; set; }

    public int OutOfStockProducts { get; set; }

    public int TotalOnHand { get; set; }

    public int TotalReserved { get; set; }

    public int TotalAvailable { get; set; }
}
