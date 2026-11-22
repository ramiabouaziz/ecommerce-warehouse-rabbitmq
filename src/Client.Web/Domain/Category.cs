namespace OnlineStore.Web.Domain;

public sealed class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(100)] public string Slug { get; set; } = "";
    [MaxLength(200)] public string Description { get; set; } = "";
    [MaxLength(30)] public string Icon { get; set; } = "grid";
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
