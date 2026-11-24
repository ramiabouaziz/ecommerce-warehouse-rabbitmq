
namespace Warehouse.Web.Models;

public class WarehouseProduct
{
    public int Id { get; set; }

    // Product identifier from the Client application
    public Guid ClientProductId { get; set; }

    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategorySlug { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string ImageUrl { get; set; } =
        "/assets/products/fallback.svg";

    public bool IsActive { get; set; } = true;

    public long CatalogVersion { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
