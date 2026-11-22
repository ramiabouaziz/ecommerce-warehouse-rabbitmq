using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using OnlineStore.Web.Data;
using OnlineStore.Web.Domain;
namespace OnlineStore.Tests;
public sealed class ModelTests
{
    // A relational SQL Server model can be inspected without connecting to a database.
    private static StoreDbContext Context() => new(new DbContextOptionsBuilder<StoreDbContext>()
        .UseSqlServer("Server=localhost;Database=ModelInspectionOnly;Trusted_Connection=True;TrustServerCertificate=True").Options);
    [Fact] public void Only_SQL_Server_provider_is_configured()
    { using var db = Context(); Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", db.Database.ProviderName); }
    [Fact] public void Initial_migration_is_discoverable()
    { using var db = Context(); Assert.Contains("20261115000100_InitialCreate", db.Database.GetMigrations()); }
    [Fact] public void Runtime_model_matches_frozen_migration_snapshot()
    { using var db = Context(); Assert.False(db.Database.HasPendingModelChanges()); }
    [Fact] public void Identity_password_hash_fixture_is_compatible()
    {
        var user = new ApplicationUser(); var hasher = new PasswordHasher<ApplicationUser>();
        var result = hasher.VerifyHashedPassword(user, DemoPasswordHash, "NovaDemo!2026");
        Assert.NotEqual(PasswordVerificationResult.Failed, result);
    }
    private const string DemoPasswordHash = "AQAAAAIAAYagAAAAEW5vdmFkZW1vMDAwMDAwMDAxcPmZIk/wPfCrRCaXHtv+w/Ncpy7FxGIC+dFXMNQZWgE=";
}
