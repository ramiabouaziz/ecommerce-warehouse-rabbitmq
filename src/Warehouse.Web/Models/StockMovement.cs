
namespace Warehouse.Web.Models;

public class StockMovement
{
    public int Id { get; set; }

    public int WarehouseProductId { get; set; }

    public WarehouseProduct WarehouseProduct { get; set; } = null!;

    // Optional reference to the related warehouse order
    public int? WarehouseOrderId { get; set; }

    public WarehouseOrder? WarehouseOrder { get; set; }

    // Examples: Inbound, Outbound, Reservation, Release, Adjustment
    public string MovementType { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string? Reference { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
