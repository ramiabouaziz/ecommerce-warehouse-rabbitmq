namespace OnlineStore.Web.Domain;

public sealed class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [MaxLength(60)] public string Sku { get; set; } = "";
    [MaxLength(160)] public string ProductName { get; set; } = "";
    [MaxLength(500)] public string ImageUrl { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
