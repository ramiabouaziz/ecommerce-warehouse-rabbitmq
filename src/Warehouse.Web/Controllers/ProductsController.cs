
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly WarehouseDbContext _context;

    private const int PageSize = 10;

    public ProductsController(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        page = Math.Max(1, page);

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

        var totalProducts = await query.CountAsync();

        var totalPages = (int)Math.Ceiling(
            totalProducts / (double)PageSize);

        var products = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var model = new ProductCatalogViewModel
        {
            Products = products,
            Search = search,
            CurrentPage = page,
            TotalPages = totalPages,
            TotalProducts = totalProducts
        };

        return View(model);
    }


    public async Task<IActionResult> Details(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        return View(product);
    }
}
