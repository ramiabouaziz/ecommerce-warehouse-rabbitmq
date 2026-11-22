namespace OnlineStore.Web.Domain;

public sealed class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    [MaxLength(100)] public string TransactionId { get; set; } = "";
    [MaxLength(4)] public string Last4 { get; set; } = "";
    [MaxLength(20)] public string Brand { get; set; } = "";
    [MaxLength(300)] public string? FailureReason { get; set; }
    [MaxLength(100)] public string? RefundTransactionId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RefundedAtUtc { get; set; }
}
