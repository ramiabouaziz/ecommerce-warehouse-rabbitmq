using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace OnlineStore.Web.Data.Migrations;

[DbContext(typeof(StoreDbContext))]
public sealed class StoreDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => InitialModelV1.Build(modelBuilder);
}
