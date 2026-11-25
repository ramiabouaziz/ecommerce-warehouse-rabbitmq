namespace Warehouse.Web.Models;

// One row per message already processed. The primary key is the MessageId,
// so the same message can never be applied twice.
public class InboxMessage
{
    public Guid Id { get; set; }

    public Guid CorrelationId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Outcome { get; set; } = string.Empty;

    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
}
