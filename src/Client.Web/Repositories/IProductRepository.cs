namespace OnlineStore.Web.Repositories;
public interface IProductRepository
{
    Task<PagedResult<Product>> SearchAsync(CatalogQuery query, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<Category>> CategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> BrandsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> FeaturedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> RecentAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> BestSellersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> RelatedAsync(Guid categoryId, Guid productId, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> SuggestAsync(string term, CancellationToken ct = default);
}
