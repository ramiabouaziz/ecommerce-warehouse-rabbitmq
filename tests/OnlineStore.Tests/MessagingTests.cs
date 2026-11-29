using System.Text.Json;
using Shared.Contracts;
using Shared.Messaging;

namespace OnlineStore.Tests;

// Tests for the message contracts and the receiving side of the messaging code.
// They need no RabbitMQ: they check the rules that the broker code relies on.
public sealed class MessagingTests
{
    // The same JSON settings the publisher and consumer use.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static IncomingMessage Wrap(IntegrationMessage message, Guid? headerMessageId = null) =>
        new(headerMessageId ?? message.MessageId,
            message.CorrelationId,
            message.GetType().Name,
            MessageNames.RoutingKey(message),
            JsonSerializer.Serialize(message, message.GetType(), Json));

    // ---- Routing keys ----

    [Fact]
    public void Every_message_type_has_its_own_routing_key()
    {
        IntegrationMessage[] all =
        [
            new OrderPlacedMessage(),
            new PaymentResultMessage(),
            new OrderCancellationRequestedMessage(),
            new OrderCancelledMessage(),
            new OrderStatusChangedMessage(),
            new ProductUpdatedMessage(),
            new StockChangedMessage()
        ];

        var keys = all.Select(MessageNames.RoutingKey).ToList();

        Assert.Equal(7, keys.Distinct().Count());
    }

    [Fact]
    public void Store_messages_match_the_warehouse_queue_binding_and_warehouse_messages_match_the_store_binding()
    {
        // The warehouse queue is bound to "store.#" and the store queue to "warehouse.#".
        Assert.StartsWith("store.", MessageNames.RoutingKey(new OrderPlacedMessage()));
        Assert.StartsWith("store.", MessageNames.RoutingKey(new PaymentResultMessage()));
        Assert.StartsWith("store.", MessageNames.RoutingKey(new OrderCancellationRequestedMessage()));
        Assert.StartsWith("store.", MessageNames.RoutingKey(new OrderCancelledMessage()));

        Assert.StartsWith("warehouse.", MessageNames.RoutingKey(new OrderStatusChangedMessage()));
        Assert.StartsWith("warehouse.", MessageNames.RoutingKey(new ProductUpdatedMessage()));
        Assert.StartsWith("warehouse.", MessageNames.RoutingKey(new StockChangedMessage()));
    }

    [Fact]
    public void Routing_keys_carry_a_version_suffix()
    {
        Assert.EndsWith(".v1", MessageNames.RoutingKey(new OrderPlacedMessage()));
        Assert.EndsWith(".v1", MessageNames.RoutingKey(new StockChangedMessage()));
    }

    // ---- The envelope every message carries ----

    [Fact]
    public void A_new_message_gets_a_unique_id_and_version_1()
    {
        var first = new StockChangedMessage();
        var second = new StockChangedMessage();

        Assert.NotEqual(Guid.Empty, first.MessageId);
        Assert.NotEqual(first.MessageId, second.MessageId);
        Assert.Equal(1, first.Version);
    }

    [Fact]
    public void Messages_are_written_as_camelCase_json()
    {
        var json = JsonSerializer.Serialize(new StockChangedMessage { AvailableQuantity = 7 }, Json);

        Assert.Contains("\"messageId\"", json);
        Assert.Contains("\"availableQuantity\":7", json);
    }

    // ---- Reading a received message ----

    [Fact]
    public void A_valid_message_is_read_back_unchanged()
    {
        var sent = new StockChangedMessage
        {
            CorrelationId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            AvailableQuantity = 12,
            StockVersion = 4
        };

        var received = Wrap(sent).ReadAs<StockChangedMessage>();

        Assert.Equal(sent.MessageId, received.MessageId);
        Assert.Equal(12, received.AvailableQuantity);
        Assert.Equal(4, received.StockVersion);
    }

    [Fact]
    public void A_message_whose_payload_id_differs_from_the_header_is_permanently_rejected()
    {
        var incoming = Wrap(new StockChangedMessage(), headerMessageId: Guid.NewGuid());

        Assert.Throws<PermanentMessageException>(() => incoming.ReadAs<StockChangedMessage>());
    }

    [Fact]
    public void Broken_json_is_permanently_rejected_so_it_goes_straight_to_the_dead_letter_queue()
    {
        var incoming = new IncomingMessage(
            Guid.NewGuid(), Guid.NewGuid(), "StockChangedMessage",
            "warehouse.stock.changed.v1", "{ this is not json");

        Assert.Throws<PermanentMessageException>(() => incoming.ReadAs<StockChangedMessage>());
    }

    [Fact]
    public void An_empty_payload_is_permanently_rejected()
    {
        var incoming = new IncomingMessage(
            Guid.NewGuid(), Guid.NewGuid(), "StockChangedMessage",
            "warehouse.stock.changed.v1", "null");

        Assert.Throws<PermanentMessageException>(() => incoming.ReadAs<StockChangedMessage>());
    }

    // ---- Queue layout ----

    [Fact]
    public void Each_main_queue_has_its_own_retry_and_dead_letter_queue()
    {
        Assert.Equal("warehouse.orders.v1", Topology.Warehouse.Main);
        Assert.Equal("warehouse.orders.retry.v1", Topology.Warehouse.Retry);
        Assert.Equal("warehouse.orders.dead.v1", Topology.Warehouse.Dead);

        Assert.Equal("store.updates.v1", Topology.Store.Main);
        Assert.Equal("store.updates.retry.v1", Topology.Store.Retry);
        Assert.Equal("store.updates.dead.v1", Topology.Store.Dead);
    }

    [Fact]
    public void A_failed_message_waits_ten_seconds_before_it_is_tried_again()
    {
        Assert.Equal(10_000, Topology.RetryDelayMilliseconds);
    }
}
