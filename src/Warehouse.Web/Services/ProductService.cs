using System.Text.RegularExpressions;
using Shared.Contracts;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;
using Warehouse.Web.Repositories;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Services;

// Outcome of a create or edit. If Field/Error are set, nothing was saved.
public record ProductSaveResult(WarehouseProduct? Product, string? Field = null, string? Error = null)
{
    public bool Succeeded => Product != null;
}

// The business rules for products. It talks to the database only through the repository
// and puts the ProductUpdated message in the outbox in the same save as the product.
public class ProductService
{
    private const int PageSize = 10;

    private readonly IProductRepository _products;
    private readonly OutboxStager _outbox;

    public ProductService(IProductRepository products, OutboxStager outbox)
    {
        _products = products;
        _outbox = outbox;
    }

    public async Task<ProductCatalogViewModel> GetCatalogPageAsync(string? search, int page)
    {
        page = Math.Max(1, page);
        search = string.IsNullOrWhiteSpace(search) ? search : search.Trim();

        var (items, total) = await _products.SearchAsync(search, page, PageSize);

        return new ProductCatalogViewModel
        {
            Products = items,
            Search = search,
            CurrentPage = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalProducts = total
        };
    }

    public Task<WarehouseProduct?> GetAsync(int id)
    {
        return _products.GetByIdAsync(id);
    }

    // Builds the edit form filled with the product's current values.
    public async Task<ProductFormViewModel?> GetFormAsync(int id)
    {
        var product = await _products.GetByIdAsync(id);

        if (product == null)
        {
            return null;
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

        await FillCategoriesAsync(model);

        return model;
    }

    // Fills the category drop-down of a form.
    public async Task FillCategoriesAsync(ProductFormViewModel model)
    {
        var categories = await _products.GetCategoriesAsync();

        model.Categories = categories
            .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(c.Name, c.Id.ToString()))
            .ToList();
    }

    public async Task<ProductSaveResult> CreateAsync(ProductFormViewModel model)
    {
        var sku = model.Sku?.Trim() ?? string.Empty;

        if (await _products.SkuExistsAsync(sku))
        {
            return new ProductSaveResult(null, nameof(model.Sku), "A product with this SKU already exists.");
        }

        var category = await FindCategoryAsync(model.CategoryId);

        if (category == null)
        {
            return new ProductSaveResult(null, nameof(model.CategoryId), "Please choose a valid category.");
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

        _products.Add(product);

        // The product and its message are saved together in one SaveChanges.
        _outbox.Stage(BuildMessage(product));

        await _products.SaveChangesAsync();

        return new ProductSaveResult(product);
    }

    // Returns null when the product does not exist.
    public async Task<ProductSaveResult?> UpdateAsync(int id, ProductFormViewModel model)
    {
        var product = await _products.GetForUpdateAsync(id);

        if (product == null)
        {
            return null;
        }

        var category = await FindCategoryAsync(model.CategoryId);

        if (category == null)
        {
            return new ProductSaveResult(null, nameof(model.CategoryId), "Please choose a valid category.");
        }

        // The SKU is never copied from the form, because orders refer to it.
        CopyFormToProduct(model, product, category);
        BumpVersion(product);

        _outbox.Stage(BuildMessage(product));

        await _products.SaveChangesAsync();

        return new ProductSaveResult(product);
    }

    // Instead of deleting, a product is deactivated. Old orders and stock history still
    // point at it, and the store hides inactive products from customers.
    // Returns false when the product does not exist.
    public async Task<bool> SetActiveAsync(int id, bool active)
    {
        var product = await _products.GetForUpdateAsync(id);

        if (product == null)
        {
            return false;
        }

        if (product.IsActive != active)
        {
            product.IsActive = active;
            BumpVersion(product);

            _outbox.Stage(BuildMessage(product));

            await _products.SaveChangesAsync();
        }

        return true;
    }

    private Task<CategoryInfo?> FindCategoryAsync(Guid? categoryId)
    {
        if (categoryId == null)
        {
            return Task.FromResult<CategoryInfo?>(null);
        }

        return _products.FindCategoryAsync(categoryId.Value);
    }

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

        while (await _products.SlugExistsAsync(slug))
        {
            slug = $"{baseSlug}-{number}";
            number++;
        }

        return slug;
    }
}
