using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Models;

namespace Warehouse.Web.Data;

public static class CatalogSeeder
{
    private record SeedCategory(Guid Id, string Name, string Slug);

    private record SeedProduct(
        Guid Id,
        Guid CategoryId,
        string Sku,
        string Slug,
        string Name,
        string Description,
        string Brand,
        string Specifications,
        decimal Price,
        int StockQuantity,
        bool IsActive,
        long CatalogVersion,
        long StockVersion,
        string ImageUrl);

    private record SeedFile(List<SeedCategory> Categories, List<SeedProduct> Products);

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("CatalogSeeder");

        // Only seed an empty warehouse. Existing products are never touched.
        if (await db.Products.AnyAsync())
            return;

        var path = Path.Combine(AppContext.BaseDirectory, "Seed", "CatalogSeed.json");

        if (!File.Exists(path))
        {
            logger.LogWarning("Catalogue seed file not found at {Path}; the warehouse starts with no products.", path);
            return;
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var seed = JsonSerializer.Deserialize<SeedFile>(await File.ReadAllTextAsync(path), options);

        if (seed is null)
            return;

        var categories = seed.Categories.ToDictionary(c => c.Id);

        foreach (var item in seed.Products)
        {
            var category = categories[item.CategoryId];

            var product = new WarehouseProduct
            {
                // The same id the store uses, so messages between the apps match.
                ClientProductId = item.Id,
                CategoryId = category.Id,
                CategoryName = category.Name,
                CategorySlug = category.Slug,
                Sku = item.Sku,
                Slug = item.Slug,
                Name = item.Name,
                Description = item.Description,
                Brand = item.Brand,
                Specifications = item.Specifications,
                Price = item.Price,
                ImageUrl = item.ImageUrl,
                IsActive = item.IsActive,
                CatalogVersion = item.CatalogVersion,
                UpdatedAtUtc = DateTime.UtcNow
            };

            db.Inventories.Add(new Inventory
            {
                WarehouseProduct = product,
                OnHandQuantity = item.StockQuantity,
                ReservedQuantity = 0,
                StockVersion = item.StockVersion,
                LastUpdatedUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();

        logger.LogInformation("Seeded {Count} warehouse products from the shared catalogue.", seed.Products.Count);
    }
}
