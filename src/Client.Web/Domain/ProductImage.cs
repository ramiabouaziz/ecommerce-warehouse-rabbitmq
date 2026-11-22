namespace OnlineStore.Web.Domain;

public sealed class ProductImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [MaxLength(500)] public string Url { get; set; } = "";
    [MaxLength(200)] public string AltText { get; set; } = "";
    public int SortOrder { get; set; }
}
