using Microsoft.AspNetCore.SignalR;
namespace OnlineStore.Web.Hubs;

// No arbitrary group-join method. SignalR uses the authenticated NameIdentifier as UserIdentifier.
[Authorize(Roles = "Customer")]
public sealed class OrderHub : Hub { }

public sealed class SignalROrderNotifier(IHubContext<OrderHub> hub) : IOrderNotifier
{
    public Task NotifyAsync(string userId, Guid orderId, OrderStatus status, CancellationToken ct = default)
        => hub.Clients.User(userId).SendAsync("OrderStatusChanged", new { orderId, status = status.ToString(), label = OrderStateRules.Label(status) }, ct);
}
