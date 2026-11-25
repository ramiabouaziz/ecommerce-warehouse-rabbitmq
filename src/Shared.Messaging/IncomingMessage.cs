namespace Shared.Messaging;

public record IncomingMessage(
    Guid MessageId,
    Guid CorrelationId,
    string Type,
    string RoutingKey,
    string Payload);

public class PermanentMessageException : Exception
{
    public PermanentMessageException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
