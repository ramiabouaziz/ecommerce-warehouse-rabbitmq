namespace OnlineStore.Web.Domain;

public sealed class WishlistItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
