namespace OnlineStore.Web.Domain;

public sealed class InboxMessage
{
    public Guid Id { get; set; }
    public Guid CorrelationId { get; set; }
    [MaxLength(100)] public string Type { get; set; } = "";
    [MaxLength(40)] public string Outcome { get; set; } = "";
    public DateTimeOffset ProcessedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
