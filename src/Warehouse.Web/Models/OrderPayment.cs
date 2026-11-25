namespace Warehouse.Web.Models;

// One row per payment attempt reported by the store. These rows are the
// reporting record for revenue: successful, refunded and declined amounts.
public class OrderPayment
{
    public int Id { get; set; }

    public int WarehouseOrderId { get; set; }

    public WarehouseOrder WarehouseOrder { get; set; } = null!;

    // Identifies the payment attempt (a retry after a decline is a new one)
    public Guid PaymentId { get; set; }

    // Pending, Declined, Succeeded or Refunded
    public string Status { get; set; } = "Pending";

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";

    public string TransactionId { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
