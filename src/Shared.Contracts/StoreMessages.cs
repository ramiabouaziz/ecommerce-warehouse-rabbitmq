namespace Shared.Contracts;

/// <summary>Transport-neutral envelope. RabbitMQ infrastructure belongs to Member 3.</summary>
public abstract record IntegrationMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid CorrelationId { get; init; }
    public int Version { get; init; } = 1;
    public DateTimeOffset OccurredAtUtc { get; init; } = DateTimeOffset.UtcNow;
}

public record CustomerSnapshot(string CustomerId, string Name, string Email, string Phone);
public record AddressSnapshot(string Recipient, string Phone, string Line1, string? Line2,
    string City, string Region, string PostalCode, string Country);
public record OrderLineSnapshot(Guid ProductId, string Sku, string Name, int Quantity, decimal UnitPrice);
public record MoneySnapshot(decimal Subtotal, decimal Shipping, decimal Tax, decimal Total, string Currency);

public sealed record OrderPlacedMessage : IntegrationMessage
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = "";
    public CustomerSnapshot Customer { get; init; } = new("", "", "", "");
    public AddressSnapshot ShippingAddress { get; init; } = new("", "", "", null, "", "", "", "");
    public IReadOnlyList<OrderLineSnapshot> Items { get; init; } = [];
    public MoneySnapshot Totals { get; init; } = new(0, 0, 0, 0, "USD");
    public string ShippingMethod { get; init; } = "Standard";
    public string? CustomerNote { get; init; }
    public string PaymentStatus { get; init; } = "Pending";
    public string? PaymentTransactionId { get; init; }
}

public sealed record PaymentResultMessage : IntegrationMessage
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public string Status { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public string TransactionId { get; init; } = "";
    public string? FailureReason { get; init; }
}

/// <summary>A full fulfilment-state update. Sequence must increase per order.</summary>
public sealed record OrderStatusChangedMessage : IntegrationMessage
{
    public Guid OrderId { get; init; }
    public string NewStatus { get; init; } = "";
    public string? Reason { get; init; }
    public string? TrackingNumber { get; init; }
    public long WarehouseSequence { get; init; }
}

/// <summary>Request only: do not stop fulfilment until the warehouse confirms Cancelled.</summary>
public sealed record OrderCancellationRequestedMessage : IntegrationMessage
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = "Customer requested cancellation.";
}

/// <summary>Definitive cancellation of an unpaid order in the store.</summary>
public sealed record OrderCancelledMessage : IntegrationMessage
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = "Unpaid order cancelled by customer.";
}

public sealed record ProductUpdatedMessage : IntegrationMessage
{
    public Guid ProductId { get; init; }
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public string CategorySlug { get; init; } = "";
    public string Sku { get; init; } = "";
    public string Slug { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Specifications { get; init; } = "";
    public decimal Price { get; init; }
    public string ImageUrl { get; init; } = "/assets/products/fallback.svg";
    public bool IsActive { get; init; } = true;
    public long CatalogVersion { get; init; }
}

/// <summary>
/// Absolute warehouse available stock, not a delta. CoveredOrderIds identifies local reservations
/// already reflected in this quantity, preventing the storefront from subtracting them twice.
/// </summary>
public sealed record StockChangedMessage : IntegrationMessage
{
    public Guid ProductId { get; init; }
    public int AvailableQuantity { get; init; }
    public long StockVersion { get; init; }
    public IReadOnlyList<Guid> CoveredOrderIds { get; init; } = [];
}
