namespace OnlineStore.Web.Services;
public interface ICatalogUpdateHandler
{
    Task<string> ApplyProductAsync(ProductUpdatedMessage message, CancellationToken ct = default);
    Task<string> ApplyStockAsync(StockChangedMessage message, CancellationToken ct = default);
}
public sealed class CatalogUpdateHandler(StoreDbContext db, ILogger<CatalogUpdateHandler> logger) : ICatalogUpdateHandler
{
    public async Task<string> ApplyProductAsync(ProductUpdatedMessage m, CancellationToken ct = default)
    {
        Validate(m, m.ProductId);
        if (m.CategoryId == Guid.Empty || m.CatalogVersion <= 0 || m.Price < 0 ||
            string.IsNullOrWhiteSpace(m.Name) || string.IsNullOrWhiteSpace(m.Sku) || string.IsNullOrWhiteSpace(m.Slug) ||
            string.IsNullOrWhiteSpace(m.CategoryName) || string.IsNullOrWhiteSpace(m.CategorySlug)) throw new StoreException("Invalid product payload.");
        if (!SafeImage(m.ImageUrl)) throw new StoreException("Product images must be local /assets/ paths or HTTPS URLs.");
        if (m.Name.Length > 160 || m.Slug.Length > 160 || m.Sku.Length > 60 || m.Brand.Length > 80 || m.Description.Length > 3000 ||
            m.Specifications.Length > 2000 || m.ImageUrl.Length > 500 || m.CategoryName.Length > 80 || m.CategorySlug.Length > 100)
            throw new StoreException("Product payload exceeds documented limits.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.InboxMessages.AnyAsync(x => x.Id == m.MessageId, ct)) return "Duplicate";
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == m.ProductId, ct);
        var outcome = "Applied";
        if (product is not null && m.CatalogVersion <= product.CatalogVersion) outcome = "IgnoredStale";
        else
        {
            var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == m.CategoryId, ct);
            if (category is null) { category = new Category { Id = m.CategoryId }; db.Categories.Add(category); }
            category.Name = m.CategoryName; category.Slug = m.CategorySlug;
            if (product is null) { product = new Product { Id = m.ProductId }; db.Products.Add(product); }
            product.CategoryId = m.CategoryId; product.Name = m.Name; product.Sku = m.Sku; product.Slug = m.Slug;
            product.Description = m.Description; product.Brand = m.Brand; product.Specifications = m.Specifications;
            product.Price = m.Price; product.ImageUrl = m.ImageUrl; product.IsActive = m.IsActive; product.CatalogVersion = m.CatalogVersion;
        }
        Record(m, outcome); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        logger.LogInformation("Product message {MessageId}: {Outcome}.", m.MessageId, outcome); return outcome;
    }
    public async Task<string> ApplyStockAsync(StockChangedMessage m, CancellationToken ct = default)
    {
        Validate(m, m.ProductId);
        if (m.AvailableQuantity < 0 || m.StockVersion <= 0 || m.CoveredOrderIds.Count > 500) throw new StoreException("Invalid stock payload.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.InboxMessages.AnyAsync(x => x.Id == m.MessageId, ct)) return "Duplicate";
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == m.ProductId, ct)
            ?? throw new StoreException("Product not yet present; retry stock update after product creation.");
        var outcome = "Applied";
        if (m.StockVersion <= product.StockVersion) outcome = "IgnoredStale";
        else
        {
            product.StockQuantity = m.AvailableQuantity; product.StockVersion = m.StockVersion;
        }
        // Even a delayed older snapshot can prove that a reservation was already covered.
        // Warehouse snapshots must include all allocations up to their monotonically increasing version.
        var covered = m.CoveredOrderIds.ToList();
        var reservations = await db.StockReservations.Where(x => x.ProductId == m.ProductId && x.IsActive && covered.Contains(x.OrderId)).ToListAsync(ct);
        foreach (var r in reservations) { product.ReservedQuantity = Math.Max(0, product.ReservedQuantity - r.Quantity); r.IsActive = false; }
        Record(m, outcome); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        logger.LogInformation("Stock message {MessageId}: {Outcome}.", m.MessageId, outcome); return outcome;
    }
    private void Record(IntegrationMessage m, string outcome) => db.InboxMessages.Add(new InboxMessage
    { Id = m.MessageId, CorrelationId = m.CorrelationId, Type = m.GetType().Name, Outcome = outcome });
    private static void Validate(IntegrationMessage m, Guid id)
    {
        if (m.Version != 1 || m.MessageId == Guid.Empty || id == Guid.Empty || m.CorrelationId != id)
            throw new StoreException("Invalid catalogue message envelope.");
    }
    private static bool SafeImage(string value) =>
        (value.StartsWith("/assets/", StringComparison.Ordinal) && !value.Contains("..")) ||
        (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps);
}
