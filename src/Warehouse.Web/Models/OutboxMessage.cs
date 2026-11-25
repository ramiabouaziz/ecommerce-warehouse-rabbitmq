namespace Warehouse.Web.Models;

// A message the warehouse wants to send. It is saved in the same database
// transaction as the business change, and sent to RabbitMQ afterwards.
public class OutboxMessage
{
    public Guid Id { get; set; }

    public Guid CorrelationId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Null means the message is still waiting to be sent.
    public DateTime? SentAtUtc { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
