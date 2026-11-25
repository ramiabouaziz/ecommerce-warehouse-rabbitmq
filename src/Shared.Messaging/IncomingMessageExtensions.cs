using System.Text.Json;
using Shared.Contracts;

namespace Shared.Messaging;

public static class IncomingMessageExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Turns the JSON text of a received message into its contract class.
    // Anything wrong with the content is permanent: retrying can never fix it.
    public static T ReadAs<T>(this IncomingMessage incoming) where T : IntegrationMessage
    {
        T? message;

        try
        {
            message = JsonSerializer.Deserialize<T>(incoming.Payload, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new PermanentMessageException("Payload is not valid JSON for " + typeof(T).Name + ".", ex);
        }

        if (message is null)
            throw new PermanentMessageException("Payload is empty.");

        if (message.MessageId != incoming.MessageId)
            throw new PermanentMessageException("MessageId in the payload does not match the message header.");

        return message;
    }
}
