using System.Text.Json;
using Shared.Contracts;
using Warehouse.Web.Data;
using Warehouse.Web.Models;

namespace Warehouse.Web.Messaging;

// Saves a message in the outbox table using the current DbContext. The message is stored
// together with the business change when SaveChanges runs, and sent to RabbitMQ afterwards.
public class OutboxStager
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WarehouseDbContext _db;

    public OutboxStager(WarehouseDbContext db)
    {
        _db = db;
    }

    public void Stage(IntegrationMessage message)
    {
        _db.OutboxMessages.Add(new OutboxMessage
        {
            Id = message.MessageId,
            CorrelationId = message.CorrelationId,
            Type = message.GetType().Name,
            RoutingKey = MessageNames.RoutingKey(message),
            Payload = JsonSerializer.Serialize(message, message.GetType(), JsonOptions),
            CreatedAtUtc = message.OccurredAtUtc.UtcDateTime
        });
    }
}
