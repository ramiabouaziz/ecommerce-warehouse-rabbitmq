using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly WarehouseDbContext _context;

    public ProductRepository(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<(List<WarehouseProduct> Items, int Total)> SearchAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(p =>
                p.Name.Contains(search) ||
                p.Sku.Contains(search) ||
                p.Brand.Contains(search) ||
                p.CategoryName.Contains(search));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<WarehouseProduct?> GetByIdAsync(int id)
    {
        return _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public Task<WarehouseProduct?> GetForUpdateAsync(int id)
    {
        return _context.Products.FirstOrDefaultAsync(p => p.Id == id);
    }

    public Task<int> CountAsync()
    {
        return _context.Products.CountAsync();
    }

    public Task<bool> SkuExistsAsync(string sku)
    {
        return _context.Products.AnyAsync(p => p.Sku == sku);
    }

    public Task<bool> SlugExistsAsync(string slug)
    {
        return _context.Products.AnyAsync(p => p.Slug == slug);
    }

    // Categories come from the products that already exist.
    public Task<List<CategoryInfo>> GetCategoriesAsync()
    {
        return _context.Products
            .AsNoTracking()
            .Select(p => new { p.CategoryId, p.CategoryName, p.CategorySlug })
            .Distinct()
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryInfo(c.CategoryId, c.CategoryName, c.CategorySlug))
            .ToListAsync();
    }

    public Task<CategoryInfo?> FindCategoryAsync(Guid categoryId)
    {
        return _context.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == categoryId)
            .Select(p => new CategoryInfo(p.CategoryId, p.CategoryName, p.CategorySlug))
            .FirstOrDefaultAsync();
    }

    public void Add(WarehouseProduct product)
    {
        _context.Products.Add(product);

        // Every product has an inventory row, starting at zero stock.
        _context.Inventories.Add(new Inventory { WarehouseProduct = product });
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
}
