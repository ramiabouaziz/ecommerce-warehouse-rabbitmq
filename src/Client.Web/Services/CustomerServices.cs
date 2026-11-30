using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
namespace OnlineStore.Web.Services;
public interface IAddressService
{
    Task<IReadOnlyList<Address>> ListAsync(string userId, CancellationToken ct = default);
    Task<Address?> GetAsync(string userId, Guid id, CancellationToken ct = default);
    Task SaveAsync(string userId, AddressVm model, CancellationToken ct = default);
    Task DeleteAsync(string userId, Guid id, CancellationToken ct = default);
    Task SetDefaultAsync(string userId, Guid id, CancellationToken ct = default);
}
public sealed class AddressService(StoreDbContext db) : IAddressService
{
    public async Task<IReadOnlyList<Address>> ListAsync(string userId, CancellationToken ct = default)
        => await db.Addresses.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.IsDefault).ThenBy(x => x.Label).ToListAsync(ct);
    public Task<Address?> GetAsync(string userId, Guid id, CancellationToken ct = default)
        => db.Addresses.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.Id == id, ct);
    public async Task SaveAsync(string userId, AddressVm model, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var addresses = await db.Addresses.Where(x => x.UserId == userId).ToListAsync(ct);
        var address = model.Id.HasValue ? addresses.SingleOrDefault(x => x.Id == model.Id) ?? throw new StoreException("Address not found.") : new Address { UserId = userId };
        var makeDefault = model.IsDefault || addresses.Count == 0 || address.IsDefault;
        if (makeDefault)
        {
            foreach (var item in addresses) item.IsDefault = false;
            await db.SaveChangesAsync(ct); // clear the filtered unique index before assigning its new owner
        }
        address.Label = model.Label.Trim(); address.Recipient = model.Recipient.Trim(); address.Phone = model.Phone.Trim();
        address.Line1 = model.Line1.Trim(); address.Line2 = model.Line2?.Trim(); address.City = model.City.Trim();
        address.Region = model.Region.Trim(); address.PostalCode = (model.PostalCode?.Trim() ?? ""); address.Country = model.Country.Trim();
        address.IsDefault = makeDefault;
        if (!model.Id.HasValue) db.Addresses.Add(address);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task DeleteAsync(string userId, Guid id, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var addresses = await db.Addresses.Where(x => x.UserId == userId).ToListAsync(ct);
        var address = addresses.SingleOrDefault(x => x.Id == id) ?? throw new StoreException("Address not found.");
        db.Addresses.Remove(address); await db.SaveChangesAsync(ct);
        if (address.IsDefault && addresses.FirstOrDefault(x => x.Id != id) is { } next) { next.IsDefault = true; await db.SaveChangesAsync(ct); }
        await tx.CommitAsync(ct);
    }
    public async Task SetDefaultAsync(string userId, Guid id, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var addresses = await db.Addresses.Where(x => x.UserId == userId).ToListAsync(ct);
        var selected = addresses.SingleOrDefault(x => x.Id == id) ?? throw new StoreException("Address not found.");
        foreach (var item in addresses) item.IsDefault = false;
        await db.SaveChangesAsync(ct); selected.IsDefault = true;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
}
public interface IWishlistService
{
    Task<IReadOnlyList<Product>> ListAsync(string userId, CancellationToken ct = default);
    Task<bool> ContainsAsync(string userId, Guid productId, CancellationToken ct = default);
    Task<bool> ToggleAsync(string userId, Guid productId, CancellationToken ct = default);
}
public sealed class WishlistService(StoreDbContext db) : IWishlistService
{
    public async Task<IReadOnlyList<Product>> ListAsync(string userId, CancellationToken ct = default)
    {
        // Load the navigation before projecting: EF cannot Include a navigation
        // after Select changes the query's entity root to Product.
        var items = await db.WishlistItems.AsNoTracking()
            .Include(x => x.Product).ThenInclude(x => x.Category)
            .Where(x => x.UserId == userId && x.Product.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.ProductId).ToListAsync(ct);
        return items.Select(x => x.Product).ToList();
    }
    public Task<bool> ContainsAsync(string userId, Guid productId, CancellationToken ct = default)
        => db.WishlistItems.AnyAsync(x => x.UserId == userId && x.ProductId == productId, ct);
    public async Task<bool> ToggleAsync(string userId, Guid productId, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var existing = await db.WishlistItems.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, ct);
        if (existing is not null) db.WishlistItems.Remove(existing);
        else
        {
            if (!await db.Products.AnyAsync(x => x.Id == productId && x.IsActive, ct)) throw new StoreException("Product not found.");
            db.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = productId });
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return existing is null;
    }
}
public interface IStoreEmailSender
{
    Task SendAsync(string recipient, string subject, string body, CancellationToken ct = default);
}
public sealed class StoreEmailSender(StoreDbContext db, IWebHostEnvironment env, IOptions<EmailOptions> options, ILogger<StoreEmailSender> logger) : IStoreEmailSender
{
    public async Task SendAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (!settings.UsesSmtp)
        {
            if (!env.IsDevelopment()) throw new InvalidOperationException("Configure an SMTP sender before enabling email in production.");
            db.DevelopmentEmails.Add(new DevelopmentEmail { Recipient = recipient, Subject = subject, Body = body });
            await db.SaveChangesAsync(ct);
            // Reset links contain bearer tokens; never copy message bodies into logs.
            logger.LogInformation("Email stored in the local development mailbox; no external email was sent.");
            return;
        }
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = string.IsNullOrWhiteSpace(settings.UserName) ? null : new NetworkCredential(settings.UserName, settings.Password)
        };
        using var message = new MailMessage(settings.From, recipient, subject, body)
        {
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, timeout.Token);
        logger.LogInformation("Email accepted by the configured SMTP server.");
    }
}
public sealed class DevelopmentAccess(IWebHostEnvironment environment, IConfiguration configuration, IHttpContextAccessor accessor)
{
    public bool Allowed => environment.IsDevelopment() && configuration.GetValue<bool>("DevelopmentTools:Enabled")
        && accessor.HttpContext?.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
}
