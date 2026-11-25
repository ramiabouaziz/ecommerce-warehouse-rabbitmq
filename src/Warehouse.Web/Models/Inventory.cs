
namespace Warehouse.Web.Models;

public class Inventory
{
    public int Id { get; set; }

    public int WarehouseProductId { get; set; }

    public WarehouseProduct WarehouseProduct { get; set; } = null!;

    // Physical quantity currently available in the warehouse
    public int OnHandQuantity { get; set; }

    // Quantity reserved for orders not yet fulfilled
    public int ReservedQuantity { get; set; }

    // Increases every time the stock quantity is published to the store
    public long StockVersion { get; set; }

    // Quantity available for new orders
    public int AvailableQuantity =>
        OnHandQuantity - ReservedQuantity;

    public DateTime LastUpdatedUtc { get; set; } =
        DateTime.UtcNow;
}
