using Microsoft.AspNetCore.SignalR;

namespace Warehouse.Web.Hubs;

// Tells every open warehouse page that something changed. The handlers call this only
// after the database transaction has committed, so the page never hears about a change
// that was rolled back.
public class DashboardNotifier
{
    private readonly IHubContext<DashboardHub> _hub;
    private readonly ILogger<DashboardNotifier> _logger;

    public DashboardNotifier(IHubContext<DashboardHub> hub, ILogger<DashboardNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task OrderReceivedAsync(string orderNumber, string customerName, decimal total, string currency, CancellationToken ct) =>
        SendAsync("OrderReceived", new { orderNumber, customerName, total, currency }, ct);

    public Task OrderChangedAsync(Guid clientOrderId, string text, CancellationToken ct) =>
        SendAsync("OrderChanged", new { orderId = clientOrderId, text }, ct);

    // A failed notification must never fail the message that caused it: the data is already
    // saved, and the page catches up the next time it refreshes.
    private async Task SendAsync(string method, object payload, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.All.SendAsync(method, payload, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Could not push {Method} to the dashboard ({Error}).", method, ex.GetType().Name);
        }
    }
}
