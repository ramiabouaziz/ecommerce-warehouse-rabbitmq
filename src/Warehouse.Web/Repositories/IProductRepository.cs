using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

// A category's id, name and slug, copied onto a product when it is saved.
public record CategoryInfo(Guid Id, string Name, string Slug);

// The repository is the only place that knows how products are stored.
// Services and controllers ask it for data and never write database queries themselves.
public interface IProductRepository
{
    Task<(List<WarehouseProduct> Items, int Total)> SearchAsync(string? search, int page, int pageSize);

    // Read-only copy, faster because EF does not track changes.
    Task<WarehouseProduct?> GetByIdAsync(int id);

    // Tracked copy, used when the caller is going to change the product and save it.
    Task<WarehouseProduct?> GetForUpdateAsync(int id);

    Task<int> CountAsync();

    Task<bool> SkuExistsAsync(string sku);

    Task<bool> SlugExistsAsync(string slug);

    Task<List<CategoryInfo>> GetCategoriesAsync();

    Task<CategoryInfo?> FindCategoryAsync(Guid categoryId);

    // Adds a new product together with its inventory row (nothing is saved yet).
    void Add(WarehouseProduct product);

    Task SaveChangesAsync();
}
