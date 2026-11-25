
namespace Warehouse.Web.Models;

public class OrderStockReservation
{
    public int Id { get; set; }

    public int WarehouseOrderId { get; set; }

    public WarehouseOrder WarehouseOrder { get; set; } = null!;

    public int WarehouseProductId { get; set; }

    public WarehouseProduct WarehouseProduct { get; set; } = null!;

    public int Quantity { get; set; }

    public int ReleasedQuantity { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ReleasedAtUtc { get; set; }

    public int RemainingQuantity => Quantity - ReleasedQuantity;
}
