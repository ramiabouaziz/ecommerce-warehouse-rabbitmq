namespace Shared.Contracts;

// DRAFT message catalogue. The team must agree on the final fields together.
// MessageId is used by consumers to detect and ignore duplicate messages.

// Client -> Warehouse
public record OrderPlaced(Guid MessageId, Guid OrderId, string CustomerId, decimal Total, DateTime PlacedAtUtc);

// Client -> Warehouse
public record PaymentCompleted(Guid MessageId, Guid OrderId, decimal Amount, string Status, DateTime PaidAtUtc);

// Warehouse -> Client
public record OrderStatusChanged(Guid MessageId, Guid OrderId, string Status, DateTime? EstimatedDeliveryUtc);

// Warehouse -> Client
public record StockUpdated(Guid MessageId, int ProductId, int Quantity);
