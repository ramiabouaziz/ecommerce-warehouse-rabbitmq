namespace OnlineStore.Web.Domain;
public enum OrderStatus { PendingPayment, Paid, SentToWarehouse, Accepted, Packing, Shipped, Delivered, Rejected, Cancelled }
public enum PaymentStatus { Pending, Succeeded, Declined, Refunded }
public enum ShippingMethod { Standard, Express }
public enum OutboxState { Pending, Sent }
