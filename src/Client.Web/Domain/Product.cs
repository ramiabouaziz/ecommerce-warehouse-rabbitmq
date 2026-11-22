namespace OnlineStore.Web.Domain;

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    [MaxLength(60)] public string Sku { get; set; } = "";
    [MaxLength(160)] public string Slug { get; set; } = "";
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(3000)] public string Description { get; set; } = "";
    [MaxLength(80)] public string Brand { get; set; } = "";
    [MaxLength(2000)] public string Specifications { get; set; } = "";
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public int StockQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int Popularity { get; set; }
    public long CatalogVersion { get; set; }
    public long StockVersion { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    [MaxLength(500)] public string ImageUrl { get; set; } = "/assets/products/fallback.svg";
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int AvailableStock => Math.Max(0, StockQuantity - ReservedQuantity);
}
