namespace Shared.Contracts;
public static class MessageNames
{
    public const string Exchange = "commerce.events";
    public const string WarehouseQueue = "warehouse.orders.v1";
    public const string StoreQueue = "store.updates.v1";
    public static string RoutingKey(IntegrationMessage message) => message switch
    {
        OrderPlacedMessage => "store.order.placed.v1",
        PaymentResultMessage => "store.payment.result.v1",
        OrderCancellationRequestedMessage => "store.order.cancellation-requested.v1",
        OrderCancelledMessage => "store.order.cancelled.v1",
        OrderStatusChangedMessage => "warehouse.order.status.v1",
        ProductUpdatedMessage => "warehouse.product.updated.v1",
        StockChangedMessage => "warehouse.stock.changed.v1",
        _ => throw new ArgumentException("Unregistered message contract.", nameof(message))
    };
}
