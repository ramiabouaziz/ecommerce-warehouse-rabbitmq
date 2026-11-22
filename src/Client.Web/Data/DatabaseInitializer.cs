using Microsoft.AspNetCore.Identity;
using OnlineStore.Web.Data.Migrations;
namespace OnlineStore.Web.Data;
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IWebHostEnvironment environment, IConfiguration configuration)
    {
        var db = services.GetRequiredService<StoreDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");
        try
        {
            var pending = await db.Database.GetPendingMigrationsAsync();
            if (pending.Any()) throw new InvalidOperationException("The database schema is not ready. Run Update-Database in Visual Studio or follow README.md. No schema was changed automatically.");
            if (environment.IsDevelopment() && configuration.GetValue<bool>("DevelopmentTools:SeedDemoData"))
            {
                await using var transaction = await db.Database.BeginTransactionAsync();

                var seedSql = MigrationSql.Read("SeedV1.sql")
                    .Replace("{", "{{")
                    .Replace("}", "}}");

                await db.Database.ExecuteSqlRawAsync(seedSql);

                await transaction.CommitAsync();
            }
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync("Customer"))
            {
                var result = await roles.CreateAsync(new IdentityRole("Customer"));
                if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
            }
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "SQL Server initialization failed. Check ConnectionStrings:DefaultConnection and apply the included migration. See README.md / Troubleshooting.");
            throw;
        }
    }
}
