namespace OnlineStore.Web.Domain;

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CheckoutKey { get; set; }
    [MaxLength(30)] public string Number { get; set; } = "";
    [MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;
    public ShippingMethod ShippingMethod { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Shipping { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    [MaxLength(3)] public string Currency { get; set; } = "USD";
    [MaxLength(120)] public string Recipient { get; set; } = "";
    [MaxLength(30)] public string Phone { get; set; } = "";
    [MaxLength(200)] public string AddressLine1 { get; set; } = "";
    [MaxLength(200)] public string? AddressLine2 { get; set; }
    [MaxLength(80)] public string City { get; set; } = "";
    [MaxLength(80)] public string Region { get; set; } = "";
    [MaxLength(20)] public string PostalCode { get; set; } = "";
    [MaxLength(80)] public string Country { get; set; } = "";
    [MaxLength(500)] public string? Note { get; set; }
    [MaxLength(500)] public string? RejectionReason { get; set; }
    [MaxLength(100)] public string? TrackingNumber { get; set; }
    public bool CancellationRequested { get; set; }
    public long WarehouseSequence { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<OrderStatusHistory> History { get; set; } = new List<OrderStatusHistory>();
    public ICollection<StockReservation> Reservations { get; set; } = new List<StockReservation>();
}
