using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

// Read queries for orders. Changing an order (accept, pack, ship...) is done by
// OrderFulfilmentService, which also stages the messages for the store.
public interface IOrderRepository
{
    Task<List<WarehouseOrder>> SearchAsync(string? search, string? status);

    Task<WarehouseOrder?> GetWithItemsAsync(int id);

    // Counts all orders, or only those with the given status.
    Task<int> CountAsync(string? status = null);
}
