namespace OnlineStore.Web.Domain;

public sealed class DevelopmentEmail
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(256)] public string Recipient { get; set; } = "";
    [MaxLength(200)] public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
