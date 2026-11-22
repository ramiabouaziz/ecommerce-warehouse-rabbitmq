namespace OnlineStore.Web.Services;
public static class OrderStateRules
{
    private static readonly IReadOnlyDictionary<OrderStatus, int> Progress = new Dictionary<OrderStatus, int>
    {
        [OrderStatus.PendingPayment] = 0, [OrderStatus.Paid] = 1, [OrderStatus.SentToWarehouse] = 2,
        [OrderStatus.Accepted] = 3, [OrderStatus.Packing] = 4, [OrderStatus.Shipped] = 5, [OrderStatus.Delivered] = 6
    };
    public static bool CanCancel(Order order) => !order.CancellationRequested &&
        order.Status is OrderStatus.PendingPayment or OrderStatus.Paid or OrderStatus.SentToWarehouse or OrderStatus.Accepted;
    public static bool CanReceive(OrderStatus current, OrderStatus next)
    {
        if (next is not (OrderStatus.Accepted or OrderStatus.Packing or OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Rejected or OrderStatus.Cancelled)) return false;
        if (current == next) return true;
        if (current is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Rejected) return false;
        if (next is OrderStatus.Rejected or OrderStatus.Cancelled)
            return current is OrderStatus.PendingPayment or OrderStatus.Paid or OrderStatus.SentToWarehouse or OrderStatus.Accepted;
        if (next is not (OrderStatus.Accepted or OrderStatus.Packing or OrderStatus.Shipped or OrderStatus.Delivered)) return false;
        return Progress.TryGetValue(current, out var from) && Progress[next] > from && current != OrderStatus.PendingPayment;
    }
    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.PendingPayment => "Awaiting payment", OrderStatus.Paid => "Paid · queued for warehouse",
        OrderStatus.SentToWarehouse => "Sent to warehouse", OrderStatus.Accepted => "Order accepted",
        OrderStatus.Packing => "Being packed", OrderStatus.Shipped => "On its way", OrderStatus.Delivered => "Delivered",
        OrderStatus.Rejected => "Order rejected", OrderStatus.Cancelled => "Cancelled", _ => status.ToString()
    };
    public static string Tone(OrderStatus status) => status switch
    {
        OrderStatus.Delivered => "success", OrderStatus.Rejected or OrderStatus.Cancelled => "danger",
        OrderStatus.PendingPayment => "warning", _ => "info"
    };
    public static int Stage(OrderStatus status) => Progress.GetValueOrDefault(status, -1);
}
