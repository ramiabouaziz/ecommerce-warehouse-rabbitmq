namespace OnlineStore.Web.Repositories;
public sealed class ProductRepository(StoreDbContext db) : IProductRepository
{
    private IQueryable<Product> Active => db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive);
    public async Task<PagedResult<Product>> SearchAsync(CatalogQuery query, CancellationToken ct = default)
    {
        var data = Active;
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            data = data.Where(p => p.Name.Contains(term) || p.Brand.Contains(term) || p.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(query.Category)) data = data.Where(p => p.Category.Slug == query.Category);
        if (!string.IsNullOrWhiteSpace(query.Brand)) data = data.Where(p => p.Brand == query.Brand);
        if (query.MinPrice.HasValue) data = data.Where(p => p.Price >= query.MinPrice.Value);
        if (query.MaxPrice.HasValue) data = data.Where(p => p.Price <= query.MaxPrice.Value);
        if (query.InStock) data = data.Where(p => p.StockQuantity > p.ReservedQuantity);
        var count = await data.CountAsync(ct);
        const int size = 12;
        query.Page = Math.Clamp(query.Page, 1, Math.Max(1, (count + size - 1) / size));
        data = query.Sort switch
        {
            "price-asc" => data.OrderBy(p => p.Price).ThenBy(p => p.Id),
            "price-desc" => data.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            "newest" => data.OrderByDescending(p => p.CreatedAtUtc).ThenBy(p => p.Id),
            "name" => data.OrderBy(p => p.Name).ThenBy(p => p.Id),
            "popular" => data.OrderByDescending(p => p.Popularity).ThenBy(p => p.Id),
            _ => data.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.Popularity).ThenBy(p => p.Id)
        };
        return new(await data.Skip((query.Page - 1) * size).Take(size).ToListAsync(ct), count, query.Page, size);
    }
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) => Active.Include(p => p.Images).SingleOrDefaultAsync(p => p.Id == id, ct);
    public Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default) => Active.Include(p => p.Images).SingleOrDefaultAsync(p => p.Slug == slug, ct);
    public async Task<IReadOnlyList<Category>> CategoriesAsync(CancellationToken ct = default) => await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    public async Task<IReadOnlyList<string>> BrandsAsync(CancellationToken ct = default) => await Active.Select(x => x.Brand).Distinct().OrderBy(x => x).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> FeaturedAsync(CancellationToken ct = default) => await Active.Where(x => x.IsFeatured).OrderByDescending(x => x.Popularity).Take(4).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> RecentAsync(CancellationToken ct = default) => await Active.OrderByDescending(x => x.CreatedAtUtc).Take(4).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> BestSellersAsync(CancellationToken ct = default) => await Active.OrderByDescending(x => x.Popularity).Take(4).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> RelatedAsync(Guid categoryId, Guid productId, CancellationToken ct = default) => await Active.Where(x => x.CategoryId == categoryId && x.Id != productId).OrderByDescending(x => x.Popularity).ThenBy(x => x.Id).Take(4).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> SuggestAsync(string term, CancellationToken ct = default) => await Active.Where(x => x.Name.Contains(term) || x.Brand.Contains(term)).OrderByDescending(x => x.Popularity).Take(5).ToListAsync(ct);
}
