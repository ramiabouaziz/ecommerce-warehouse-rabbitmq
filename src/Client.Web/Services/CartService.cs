using System.Data;
using System.Text.Json;
namespace OnlineStore.Web.Services;
public interface ICartService
{
    Task<CartVm> GetAsync(ShippingMethod method = ShippingMethod.Standard, CancellationToken ct = default);
    Task AddAsync(Guid productId, int quantity, CancellationToken ct = default);
    Task UpdateAsync(Guid productId, int quantity, CancellationToken ct = default);
    Task RemoveAsync(Guid productId, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
    Task MergeGuestAsync(string userId, CancellationToken ct = default);
}
public sealed class CartService(StoreDbContext db, IHttpContextAccessor accessor, IOrderTotalCalculator calculator) : ICartService
{
    private const string SessionKey = "nova-guest-cart-v1";
    private HttpContext Http => accessor.HttpContext ?? throw new InvalidOperationException("Cart requires an HTTP request.");
    private string? UserId => Http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    private Dictionary<Guid, int> Guest()
    {
        try { return JsonSerializer.Deserialize<Dictionary<Guid, int>>(Http.Session.GetString(SessionKey) ?? "{}") ?? []; }
        catch (JsonException) { Http.Session.Remove(SessionKey); return []; }
    }
    private void WriteGuest(Dictionary<Guid, int> data) => Http.Session.SetString(SessionKey, JsonSerializer.Serialize(data));
    public async Task<CartVm> GetAsync(ShippingMethod method = ShippingMethod.Standard, CancellationToken ct = default)
    {
        List<CartLineVm> lines;
        if (UserId is { } userId)
        {
            lines = await db.CartItems.AsNoTracking().Where(x => x.Cart.UserId == userId)
                .Select(x => new CartLineVm(x.ProductId, x.Product.Name, x.Product.Slug, x.Product.ImageUrl,
                    x.Product.Price, x.Quantity, (x.Product.StockQuantity > x.Product.ReservedQuantity ? x.Product.StockQuantity - x.Product.ReservedQuantity : 0), x.Product.IsActive)).ToListAsync(ct);
        }
        else
        {
            var guest = Guest();
            var ids = guest.Keys.ToList();
            var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(ct);
            lines = products.Select(p => new CartLineVm(p.Id, p.Name, p.Slug, p.ImageUrl, p.Price,
                Math.Clamp(guest[p.Id], 1, 99), p.AvailableStock, p.IsActive)).ToList();
        }
        return new(lines, calculator.Calculate(lines.Select(x => (x.UnitPrice, x.Quantity)), method));
    }
    public Task AddAsync(Guid productId, int quantity, CancellationToken ct = default) => ChangeAsync(productId, quantity, true, ct);
    public Task UpdateAsync(Guid productId, int quantity, CancellationToken ct = default) => ChangeAsync(productId, quantity, false, ct);
    private async Task ChangeAsync(Guid productId, int quantity, bool add, CancellationToken ct)
    {
        if (quantity is < 1 or > 99) throw new StoreException("Choose a quantity from 1 to 99.");
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == productId, ct)
            ?? throw new StoreException("This product was not found.");
        if (UserId is not { } userId)
        {
            var guest = Guest();
            var target = add ? guest.GetValueOrDefault(productId) + quantity : quantity;
            guest[productId] = CartRules.ValidateQuantity(target, product.AvailableStock, product.IsActive);
            WriteGuest(guest); return;
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var cart = await db.Carts.Include(x => x.Items).SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is null) { cart = new Cart { UserId = userId }; db.Carts.Add(cart); }
        var item = cart.Items.SingleOrDefault(x => x.ProductId == productId);
        var desired = add ? (item?.Quantity ?? 0) + quantity : quantity;
        CartRules.ValidateQuantity(desired, product.AvailableStock, product.IsActive);
        if (item is null) cart.Items.Add(new CartItem { ProductId = productId, Quantity = desired });
        else item.Quantity = desired;
        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
    }
    public async Task RemoveAsync(Guid productId, CancellationToken ct = default)
    {
        if (UserId is not { } userId) { var guest = Guest(); guest.Remove(productId); WriteGuest(guest); return; }
        var item = await db.CartItems.SingleOrDefaultAsync(x => x.Cart.UserId == userId && x.ProductId == productId, ct);
        if (item is not null) { db.CartItems.Remove(item); await db.SaveChangesAsync(ct); }
    }
    public async Task ClearAsync(CancellationToken ct = default)
    {
        if (UserId is not { } userId) { Http.Session.Remove(SessionKey); return; }
        var items = await db.CartItems.Where(x => x.Cart.UserId == userId).ToListAsync(ct);
        db.CartItems.RemoveRange(items); await db.SaveChangesAsync(ct);
    }
    public async Task MergeGuestAsync(string userId, CancellationToken ct = default)
    {
        var guest = Guest(); if (guest.Count == 0) return;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var cart = await db.Carts.Include(x => x.Items).SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is null) { cart = new Cart { UserId = userId }; db.Carts.Add(cart); }
        var ids = guest.Keys.ToList();
        var products = await db.Products.Where(x => ids.Contains(x.Id) && x.IsActive).ToListAsync(ct);
        foreach (var p in products)
        {
            var item = cart.Items.SingleOrDefault(x => x.ProductId == p.Id);
            var amount = CartRules.MergeQuantity(item?.Quantity ?? 0, Math.Clamp(guest[p.Id], 0, 99), p.AvailableStock);
            if (amount == 0) { if (item is not null) db.CartItems.Remove(item); continue; }
            if (item is null) cart.Items.Add(new CartItem { ProductId = p.Id, Quantity = amount }); else item.Quantity = amount;
        }
        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        Http.Session.Remove(SessionKey);
    }
}
