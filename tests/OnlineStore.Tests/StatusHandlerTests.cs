using Microsoft.Extensions.Logging.Abstractions;
using OnlineStore.Web.Domain;
using OnlineStore.Web.Services;
using Shared.Contracts;
namespace OnlineStore.Tests;
public sealed class StatusHandlerTests
{
    private sealed class Store(StatusUpdateResult result) : IIncomingOrderStore
    {
        public int Calls { get; private set; }
        public Task<StatusUpdateResult> ApplyAtomicallyAsync(OrderStatusChangedMessage m, CancellationToken ct = default) { Calls++; return Task.FromResult(result); }
    }
    private sealed class Notifier(bool fail = false) : IOrderNotifier
    {
        public int Calls { get; private set; }
        public Task NotifyAsync(string userId, Guid id, OrderStatus status, CancellationToken ct = default)
        { Calls++; return fail ? Task.FromException(new InvalidOperationException("Browser offline")) : Task.CompletedTask; }
    }
    private static OrderStatusChangedMessage Message(Guid id) => new() { OrderId = id, CorrelationId = id, NewStatus = "Accepted", WarehouseSequence = 1 };
    [Fact] public async Task Applied_update_notifies_the_owner()
    {
        var id = Guid.NewGuid(); var store = new Store(new("Applied", id, "customer-1", OrderStatus.Accepted)); var notifier = new Notifier();
        var handler = new OrderStatusUpdateHandler(store, notifier, NullLogger<OrderStatusUpdateHandler>.Instance);
        Assert.True((await handler.ApplyAsync(Message(id), TestContext.Current.CancellationToken)).Changed); Assert.Equal(1, notifier.Calls);
    }
    [Theory] [InlineData("Duplicate")] [InlineData("IgnoredStale")]
    public async Task Duplicate_or_stale_update_does_not_notify(string outcome)
    {
        var id = Guid.NewGuid(); var store = new Store(new(outcome, id, "customer-1", OrderStatus.Accepted)); var notifier = new Notifier();
        await new OrderStatusUpdateHandler(store, notifier, NullLogger<OrderStatusUpdateHandler>.Instance).ApplyAsync(Message(id), TestContext.Current.CancellationToken); Assert.Equal(0, notifier.Calls);
    }
    [Fact] public async Task Notification_failure_does_not_undo_persisted_update()
    {
        var id = Guid.NewGuid(); var store = new Store(new("Applied", id, "customer-1", OrderStatus.Accepted));
        Assert.True((await new OrderStatusUpdateHandler(store, new Notifier(true), NullLogger<OrderStatusUpdateHandler>.Instance).ApplyAsync(Message(id), TestContext.Current.CancellationToken)).Changed);
    }
    [Fact] public async Task Invalid_envelope_does_not_reach_storage()
    {
        var id = Guid.NewGuid(); var store = new Store(new("Applied", id, "customer-1", OrderStatus.Accepted));
        var handler = new OrderStatusUpdateHandler(store, new Notifier(), NullLogger<OrderStatusUpdateHandler>.Instance);
        await Assert.ThrowsAsync<StoreException>(() => handler.ApplyAsync(Message(id) with { CorrelationId = Guid.NewGuid() }, TestContext.Current.CancellationToken)); Assert.Equal(0, store.Calls);
    }
}
