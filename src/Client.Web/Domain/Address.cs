namespace OnlineStore.Web.Domain;

public sealed class Address
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(450)] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [MaxLength(40)] public string Label { get; set; } = "Home";
    [MaxLength(120)] public string Recipient { get; set; } = "";
    [MaxLength(30)] public string Phone { get; set; } = "";
    [MaxLength(200)] public string Line1 { get; set; } = "";
    [MaxLength(200)] public string? Line2 { get; set; }
    [MaxLength(80)] public string City { get; set; } = "";
    [MaxLength(80)] public string Region { get; set; } = "";
    [MaxLength(20)] public string PostalCode { get; set; } = "";
    [MaxLength(80)] public string Country { get; set; } = "Lebanon";
    public bool IsDefault { get; set; }
}
