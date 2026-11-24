using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Warehouse.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStockReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderStockReservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarehouseOrderId = table.Column<int>(type: "int", nullable: false),
                    WarehouseProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    ReleasedQuantity = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStockReservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderStockReservations_Orders_WarehouseOrderId",
                        column: x => x.WarehouseOrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderStockReservations_Products_WarehouseProductId",
                        column: x => x.WarehouseProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStockReservations_WarehouseOrderId_WarehouseProductId",
                table: "OrderStockReservations",
                columns: new[] { "WarehouseOrderId", "WarehouseProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderStockReservations_WarehouseProductId",
                table: "OrderStockReservations",
                column: "WarehouseProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderStockReservations");
        }
    }
}
