namespace OnlineStore.Web.Domain;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public Guid CorrelationId { get; set; }
    [MaxLength(100)] public string Type { get; set; } = "";
    [MaxLength(120)] public string RoutingKey { get; set; } = "";
    public string Payload { get; set; } = "";
    public OutboxState State { get; set; } = OutboxState.Pending;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SentAtUtc { get; set; }
    public int Attempts { get; set; }
    [MaxLength(1000)] public string? LastError { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}
