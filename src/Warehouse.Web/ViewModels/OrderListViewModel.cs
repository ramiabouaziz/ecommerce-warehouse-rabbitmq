
using Warehouse.Web.Models;

namespace Warehouse.Web.ViewModels;

public class OrderListViewModel
{
    public List<WarehouseOrder> Orders { get; set; } = [];

    public string? Search { get; set; }

    public string? Status { get; set; }

    public int TotalOrders { get; set; }

    public int PendingOrders { get; set; }

    public int ProcessingOrders { get; set; }

    public int ShippedOrders { get; set; }

    public int DeliveredOrders { get; set; }

    public int CancelledOrders { get; set; }
}
