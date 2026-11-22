namespace OnlineStore.Web.Repositories;
public interface IOrderRepository
{
    Task<Order?> OwnedAsync(Guid id, string userId, CancellationToken ct = default);
    Task<PagedResult<Order>> ListAsync(string userId, string? status, int page, CancellationToken ct = default);
}
public sealed class OrderRepository(StoreDbContext db) : IOrderRepository
{
    public Task<Order?> OwnedAsync(Guid id, string userId, CancellationToken ct = default)
        => db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Payments).Include(o => o.History)
            .AsSplitQuery().SingleOrDefaultAsync(o => o.Id == id && o.UserId == userId, ct);
    public async Task<PagedResult<Order>> ListAsync(string userId, string? status, int page, CancellationToken ct = default)
    {
        var data = db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Payments).Where(o => o.UserId == userId);
        if (Enum.TryParse<OrderStatus>(status, out var parsed) && Enum.IsDefined(parsed)) data = data.Where(o => o.Status == parsed);
        const int size = 8;
        var count = await data.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (count + size - 1) / size));
        return new(await data.OrderByDescending(o => o.CreatedAtUtc).Skip((page - 1) * size).Take(size).AsSplitQuery().ToListAsync(ct), count, page, size);
    }
}
