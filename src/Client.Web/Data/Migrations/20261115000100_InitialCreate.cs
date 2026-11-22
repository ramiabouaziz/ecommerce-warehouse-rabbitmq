using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace OnlineStore.Web.Data.Migrations;

[DbContext(typeof(StoreDbContext))]
[Migration("20261115000100_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql(MigrationSql.Read("SchemaV1.sql"));
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
        => InitialModelV1.Build(modelBuilder);
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("WishlistItems");
        migrationBuilder.DropTable("DevelopmentEmails");
        migrationBuilder.DropTable("InboxMessages");
        migrationBuilder.DropTable("OutboxMessages");
        migrationBuilder.DropTable("StockReservations");
        migrationBuilder.DropTable("OrderStatusHistory");
        migrationBuilder.DropTable("Payments");
        migrationBuilder.DropTable("OrderItems");
        migrationBuilder.DropTable("Orders");
        migrationBuilder.DropTable("CartItems");
        migrationBuilder.DropTable("Carts");
        migrationBuilder.DropTable("Addresses");
        migrationBuilder.DropTable("ProductImages");
        migrationBuilder.DropTable("Products");
        migrationBuilder.DropTable("Categories");
        migrationBuilder.DropTable("AspNetUserTokens");
        migrationBuilder.DropTable("AspNetUserRoles");
        migrationBuilder.DropTable("AspNetUserLogins");
        migrationBuilder.DropTable("AspNetUserClaims");
        migrationBuilder.DropTable("AspNetRoleClaims");
        migrationBuilder.DropTable("AspNetUsers");
        migrationBuilder.DropTable("AspNetRoles");
    }
}
