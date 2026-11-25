
namespace Warehouse.Web.Models;

public class WarehouseOrderItem
{
    public int Id { get; set; }

    public int WarehouseOrderId { get; set; }

    public WarehouseOrder WarehouseOrder { get; set; } = null!;

    // Original product identifier from the Client application
    public Guid ClientProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}
