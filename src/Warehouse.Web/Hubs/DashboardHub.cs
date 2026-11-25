using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Warehouse.Web.Hubs;

// Only signed-in warehouse staff can connect. The hub has no methods of its own:
// the server pushes events to the browsers, the browsers never call the server through it.
[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class DashboardHub : Hub
{
}
