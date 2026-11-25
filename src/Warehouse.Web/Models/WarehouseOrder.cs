
namespace Warehouse.Web.Models;

public class WarehouseOrder
{
    public int Id { get; set; }

    // Original order identifier from the Client application
    public Guid ClientOrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    // Customer information snapshot
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    // Shipping address snapshot
    public string Recipient { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public string PaymentStatus { get; set; } = "Pending";

    public string ShippingMethod { get; set; } = "Standard";

    public string? CustomerNote { get; set; }

    public string? TrackingNumber { get; set; }

    public string? CancellationReason { get; set; }

    // Order totals
    public decimal Subtotal { get; set; }
    public decimal Shipping { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "USD";

    public long WarehouseSequence { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<WarehouseOrderItem> Items { get; set; } =
        new List<WarehouseOrderItem>();
}
