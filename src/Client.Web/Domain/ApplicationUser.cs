using Microsoft.AspNetCore.Identity;
namespace OnlineStore.Web.Domain;
public sealed class ApplicationUser : IdentityUser
{
    [MaxLength(120)] public string FullName { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
