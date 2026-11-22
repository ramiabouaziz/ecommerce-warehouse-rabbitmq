using Microsoft.EntityFrameworkCore.Design;
namespace OnlineStore.Web.Data;

/// <summary>Lets EF tools build the model without starting the website or seeding.</summary>
public sealed class StoreDbContextFactory : IDesignTimeDbContextFactory<StoreDbContext>
{
    public StoreDbContext CreateDbContext(string[] args)
    {
        var current = Directory.GetCurrentDirectory();
        var project = File.Exists(Path.Combine(current, "appsettings.json"))
            ? current : Path.Combine(current, "src", "OnlineStore.Web");
        var configuration = new ConfigurationBuilder().SetBasePath(project)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<StoreDbContextFactory>(optional: true)
            .AddEnvironmentVariables().Build();
        return new StoreDbContext(new DbContextOptionsBuilder<StoreDbContext>()
            .UseSqlServer(configuration.GetConnectionString("DefaultConnection"), sql => sql.CommandTimeout(60)).Options);
    }
}
