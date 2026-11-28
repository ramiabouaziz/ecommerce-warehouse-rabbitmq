using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Warehouse.Web.Data;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly WarehouseDbContext _context;
    private readonly OutboxStager _outbox;

    private const int PageSize = 10;

    public ProductsController(WarehouseDbContext context, OutboxStager outbox)
    {
        _context = context;
        _outbox = outbox;
    }

    // Used to copy a category's id, name and slug onto a product.
    private record CategoryInfo(Guid Id, string Name, string Slug);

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

    // ---- Create, edit, activate: Admin and Manager only ----

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel();
        await LoadCategoriesAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        var sku = model.Sku?.Trim() ?? string.Empty;

        if (await _context.Products.AnyAsync(p => p.Sku == sku))
        {
            ModelState.AddModelError(nameof(model.Sku), "A product with this SKU already exists.");
        }

        var category = await FindCategoryAsync(model.CategoryId);

        if (category == null && model.CategoryId != null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");
        }

        if (!ModelState.IsValid || category == null)
        {
            await LoadCategoriesAsync(model);
            return View(model);
        }

        var product = new WarehouseProduct
        {
            // The id the store will use for this product too.
            ClientProductId = Guid.NewGuid(),
            Sku = sku,
            Slug = await MakeUniqueSlugAsync(model.Name),
            CatalogVersion = 1
        };

        CopyFormToProduct(model, product, category);

        _context.Products.Add(product);

        // Every product has an inventory row, starting at zero stock.
        _context.Inventories.Add(new Inventory { WarehouseProduct = product });

        // The product and its message are saved together in one SaveChanges.
        _outbox.Stage(BuildMessage(product));

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Product created and sent to the store.";

        return RedirectToAction(nameof(Details), new { id = product.Id });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Sku = product.Sku,
            Brand = product.Brand,
            CategoryId = product.CategoryId,
            Price = product.Price,
            Description = product.Description,
            Specifications = product.Specifications,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive
        };

        await LoadCategoriesAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        // The SKU never changes after creation, because orders refer to it.
        model.Id = id;
        model.Sku = product.Sku;
        ModelState.Remove(nameof(model.Sku));

        var category = await FindCategoryAsync(model.CategoryId);

        if (category == null && model.CategoryId != null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");
        }

        if (!ModelState.IsValid || category == null)
        {
            await LoadCategoriesAsync(model);
            return View(model);
        }

        CopyFormToProduct(model, product, category);
        BumpVersion(product);

        _outbox.Stage(BuildMessage(product));

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Product updated and sent to the store.";

        return RedirectToAction(nameof(Details), new { id = product.Id });
    }

    // Instead of deleting, a product is deactivated. Old orders and stock history still
    // point at it, and the store hides inactive products from customers.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        if (product.IsActive != active)
        {
            product.IsActive = active;
            BumpVersion(product);

            _outbox.Stage(BuildMessage(product));

            await _context.SaveChangesAsync();
        }

        TempData["SuccessMessage"] = active
            ? "Product activated and sent to the store."
            : "Product deactivated and sent to the store.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- helpers ----

    private static void CopyFormToProduct(
        ProductFormViewModel model, WarehouseProduct product, CategoryInfo category)
    {
        product.Name = model.Name.Trim();
        product.Brand = model.Brand?.Trim() ?? string.Empty;
        product.CategoryId = category.Id;
        product.CategoryName = category.Name;
        product.CategorySlug = category.Slug;
        product.Price = model.Price;
        product.Description = model.Description?.Trim() ?? string.Empty;
        product.Specifications = model.Specifications?.Trim() ?? string.Empty;
        product.ImageUrl = model.ImageUrl.Trim();
        product.IsActive = model.IsActive;
        product.UpdatedAtUtc = DateTime.UtcNow;
    }

    // The store ignores a product message whose version is not higher than the one it has.
    private static void BumpVersion(WarehouseProduct product)
    {
        product.CatalogVersion = Math.Max(product.CatalogVersion, 1) + 1;
        product.UpdatedAtUtc = DateTime.UtcNow;
    }

    private static ProductUpdatedMessage BuildMessage(WarehouseProduct product)
    {
        return new ProductUpdatedMessage
        {
            CorrelationId = product.ClientProductId,
            ProductId = product.ClientProductId,
            CategoryId = product.CategoryId,
            CategoryName = product.CategoryName,
            CategorySlug = product.CategorySlug,
            Sku = product.Sku,
            Slug = product.Slug,
            Name = product.Name,
            Description = product.Description,
            Brand = product.Brand,
            Specifications = product.Specifications,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive,
            CatalogVersion = product.CatalogVersion
        };
    }

    // Categories come from the products that already exist.
    private async Task LoadCategoriesAsync(ProductFormViewModel model)
    {
        var categories = await _context.Products
            .AsNoTracking()
            .Select(p => new { p.CategoryId, p.CategoryName })
            .Distinct()
            .OrderBy(c => c.CategoryName)
            .ToListAsync();

        model.Categories = categories
            .Select(c => new SelectListItem(c.CategoryName, c.CategoryId.ToString()))
            .ToList();
    }

    private async Task<CategoryInfo?> FindCategoryAsync(Guid? categoryId)
    {
        if (categoryId == null)
        {
            return null;
        }

        return await _context.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == categoryId)
            .Select(p => new CategoryInfo(p.CategoryId, p.CategoryName, p.CategorySlug))
            .FirstOrDefaultAsync();
    }

    private async Task<string> MakeUniqueSlugAsync(string name)
    {
        var baseSlug = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

        if (baseSlug.Length == 0)
        {
            baseSlug = "product";
        }

        if (baseSlug.Length > 150)
        {
            baseSlug = baseSlug[..150].Trim('-');
        }

        var slug = baseSlug;
        var number = 2;

        while (await _context.Products.AnyAsync(p => p.Slug == slug))
        {
            slug = $"{baseSlug}-{number}";
            number++;
        }

        return slug;
    }
}
