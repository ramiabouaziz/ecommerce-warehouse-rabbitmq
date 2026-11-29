using Warehouse.Web.Models;
using Warehouse.Web.Repositories;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Services;

// Reading orders for the Orders pages. Changing an order is OrderFulfilmentService's job.
public class OrderQueryService
{
    private readonly IOrderRepository _orders;

    public OrderQueryService(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<OrderListViewModel> GetListAsync(string? search, string? status)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
        }

        var orders = await _orders.SearchAsync(search, status);

        return new OrderListViewModel
        {
            Orders = orders,
            Search = search,
            Status = status,
            TotalOrders = orders.Count,
            PendingOrders = orders.Count(o => o.Status == "Pending"),

            // "Processing" on the screens means Accepted or Packing.
            ProcessingOrders = orders.Count(o =>
                o.Status == "Accepted" || o.Status == "Packing"),

            ShippedOrders = orders.Count(o => o.Status == "Shipped"),
            DeliveredOrders = orders.Count(o => o.Status == "Delivered"),
            CancelledOrders = orders.Count(o => o.Status == "Cancelled")
        };
    }

    public Task<WarehouseOrder?> GetAsync(int id)
    {
        return _orders.GetWithItemsAsync(id);
    }
}
