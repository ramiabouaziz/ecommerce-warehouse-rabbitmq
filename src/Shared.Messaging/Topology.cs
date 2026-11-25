using Shared.Contracts;

namespace Shared.Messaging;

public record QueueNames(string Main, string Retry, string Dead);

public static class Topology
{
    public const int RetryDelayMilliseconds = 10_000;

    public static readonly QueueNames Warehouse = new(
        MessageNames.WarehouseQueue,
        "warehouse.orders.retry.v1",
        "warehouse.orders.dead.v1");

    public static readonly QueueNames Store = new(
        MessageNames.StoreQueue,
        "store.updates.retry.v1",
        "store.updates.dead.v1");
}
