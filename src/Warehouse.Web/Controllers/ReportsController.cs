
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Warehouse.Web.Data;
using Warehouse.Web.Services;
using Warehouse.Web.ViewModels;
using ClosedXML.Excel;

namespace Warehouse.Web.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class ReportsController : Controller
{
    private readonly WarehouseDbContext _context;
    private readonly RestockAdviceService _restockAdvice;

    public ReportsController(WarehouseDbContext context, RestockAdviceService restockAdvice)
    {
        _context = context;
        _restockAdvice = restockAdvice;
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel()
    {
        var model = await GetReportDataAsync();

        using var workbook = new XLWorkbook();

        // Sheet 1: Summary
        var summary = workbook.Worksheets.Add("Summary");

        summary.Cell("A1").Value = "Warehouse Reports & Analytics";
        summary.Cell("A1").Style.Font.Bold = true;
        summary.Cell("A1").Style.Font.FontSize = 16;

        summary.Cell("A3").Value = "Inventory Summary";
        summary.Cell("A3").Style.Font.Bold = true;

        summary.Cell("A4").Value = "Total Products";
        summary.Cell("B4").Value = model.TotalProducts;
        summary.Cell("A5").Value = "On-Hand Units";
        summary.Cell("B5").Value = model.TotalOnHandUnits;
        summary.Cell("A6").Value = "Reserved Units";
        summary.Cell("B6").Value = model.TotalReservedUnits;
        summary.Cell("A7").Value = "Available Units";
        summary.Cell("B7").Value = model.TotalAvailableUnits;
        summary.Cell("A8").Value = "Low Stock Products";
        summary.Cell("B8").Value = model.LowStockProducts;
        summary.Cell("A9").Value = "Out of Stock Products";
        summary.Cell("B9").Value = model.OutOfStockProducts;

        summary.Cell("A11").Value = "Order Summary";
        summary.Cell("A11").Style.Font.Bold = true;

        summary.Cell("A12").Value = "Total Orders";
        summary.Cell("B12").Value = model.TotalOrders;
        summary.Cell("A13").Value = "Pending";
        summary.Cell("B13").Value = model.PendingOrders;
        summary.Cell("A14").Value = "Processing";
        summary.Cell("B14").Value = model.ProcessingOrders;
        summary.Cell("A15").Value = "Shipped";
        summary.Cell("B15").Value = model.ShippedOrders;
        summary.Cell("A16").Value = "Delivered";
        summary.Cell("B16").Value = model.DeliveredOrders;
        summary.Cell("A17").Value = "Cancelled";
        summary.Cell("B17").Value = model.CancelledOrders;

        summary.Cell("A19").Value = "Stock Movement Summary";
        summary.Cell("A19").Style.Font.Bold = true;

        summary.Cell("A20").Value = "Total Movements";
        summary.Cell("B20").Value = model.TotalStockMovements;
        summary.Cell("A21").Value = "Inbound";
        summary.Cell("B21").Value = model.InboundMovements;
        summary.Cell("A22").Value = "Outbound";
        summary.Cell("B22").Value = model.OutboundMovements;
        summary.Cell("A23").Value = "Adjustments";
        summary.Cell("B23").Value = model.AdjustmentMovements;

        summary.Columns().AdjustToContents();

        // Sheet 2: Inventory
        var inventory = workbook.Worksheets.Add("Inventory");

        inventory.Cell(1, 1).Value = "Product";
        inventory.Cell(1, 2).Value = "SKU";
        inventory.Cell(1, 3).Value = "On-Hand";
        inventory.Cell(1, 4).Value = "Reserved";
        inventory.Cell(1, 5).Value = "Available";

        var inventoryRow = 2;

        foreach (var item in model.InventoryItems)
        {
            inventory.Cell(inventoryRow, 1).Value = item.WarehouseProduct.Name;
            inventory.Cell(inventoryRow, 2).Value = item.WarehouseProduct.Sku;
            inventory.Cell(inventoryRow, 3).Value = item.OnHandQuantity;
            inventory.Cell(inventoryRow, 4).Value = item.ReservedQuantity;
            inventory.Cell(inventoryRow, 5).Value = item.AvailableQuantity;

            inventoryRow++;
        }

        // Sheet 3: Recent Orders
        var orders = workbook.Worksheets.Add("Orders");

        orders.Cell(1, 1).Value = "Order Number";
        orders.Cell(1, 2).Value = "Customer";
        orders.Cell(1, 3).Value = "Payment Status";
        orders.Cell(1, 4).Value = "Order Status";
        orders.Cell(1, 5).Value = "Total";
        orders.Cell(1, 6).Value = "Currency";
        orders.Cell(1, 7).Value = "Date";

        var orderRow = 2;

        foreach (var order in model.RecentOrders)
        {
            orders.Cell(orderRow, 1).Value = order.OrderNumber;
            orders.Cell(orderRow, 2).Value = order.CustomerName;
            orders.Cell(orderRow, 3).Value = order.PaymentStatus;
            orders.Cell(orderRow, 4).Value = order.Status;
            orders.Cell(orderRow, 5).Value = order.Total;
            orders.Cell(orderRow, 6).Value = order.Currency;
            orders.Cell(orderRow, 7).Value = order.CreatedAtUtc;

            orderRow++;
        }

        // Sheet 4: Stock Movements
        var movements = workbook.Worksheets.Add("Stock Movements");

        movements.Cell(1, 1).Value = "Product";
        movements.Cell(1, 2).Value = "SKU";
        movements.Cell(1, 3).Value = "Movement Type";
        movements.Cell(1, 4).Value = "Quantity";
        movements.Cell(1, 5).Value = "Reason";
        movements.Cell(1, 6).Value = "Reference";
        movements.Cell(1, 7).Value = "Date";

        var movementRow = 2;

        foreach (var movement in model.RecentStockMovements)
        {
            movements.Cell(movementRow, 1).Value = movement.WarehouseProduct.Name;
            movements.Cell(movementRow, 2).Value = movement.WarehouseProduct.Sku;
            movements.Cell(movementRow, 3).Value = movement.MovementType;
            movements.Cell(movementRow, 4).Value = movement.Quantity;
            movements.Cell(movementRow, 5).Value = movement.Reason;
            movements.Cell(movementRow, 6).Value = movement.Reference ?? "";
            movements.Cell(movementRow, 7).Value = movement.CreatedAtUtc;

            movementRow++;
        }

        // Format all worksheets
        foreach (var worksheet in workbook.Worksheets)
        {
            var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 1;

            worksheet.Row(1).Style.Font.Bold = true;
            worksheet.Row(1).Style.Fill.BackgroundColor = XLColor.LightBlue;

            worksheet.Columns().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var fileName = $"Warehouse_Report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    public async Task<IActionResult> Index()
    {
        var model = await GetReportDataAsync();

        return View(model);
    }

    // Asks the AI (or the rule-based fallback) for restock advice, then shows the normal report page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestockAdvice(CancellationToken cancellationToken)
    {
        var model = await GetReportDataAsync();
        model.RestockAdvice = await _restockAdvice.GetAdviceAsync(cancellationToken);

        return View("Index", model);
    }

    public async Task<IActionResult> ExportPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var model = await GetReportDataAsync();

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header()
                    .Column(column =>
                    {
                        column.Item()
                            .Text("WAREHOUSE MANAGEMENT SYSTEM")
                            .FontSize(18)
                            .Bold()
                            .FontColor(Colors.Blue.Darken3);

                        column.Item()
                            .Text("Reports & Analytics")
                            .FontSize(13)
                            .SemiBold();

                        column.Item()
                            .Text($"Generated: {DateTime.Now:dd MMM yyyy, HH:mm}")
                            .FontSize(9)
                            .FontColor(Colors.Grey.Darken1);

                        column.Item()
                            .PaddingVertical(8)
                            .LineHorizontal(1)
                            .LineColor(Colors.Grey.Lighten1);
                    });

                page.Content()
                    .PaddingVertical(10)
                    .Column(column =>
                    {
                        column.Spacing(12);

                        // Inventory summary
                        column.Item().Text("Inventory Summary")
                            .FontSize(13).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                            });

                            AddHeader(table, "Metric", "Value");

                            AddRow(table, "Total Products", model.TotalProducts.ToString());
                            AddRow(table, "On-Hand Units", model.TotalOnHandUnits.ToString());
                            AddRow(table, "Reserved Units", model.TotalReservedUnits.ToString());
                            AddRow(table, "Available Units", model.TotalAvailableUnits.ToString());
                            AddRow(table, "Low Stock Products", model.LowStockProducts.ToString());
                            AddRow(table, "Out of Stock Products", model.OutOfStockProducts.ToString());
                        });

                        // Order summary
                        column.Item().Text("Order Summary")
                            .FontSize(13).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                            });

                            AddHeader(table, "Order Status", "Number of Orders");

                            AddRow(table, "Pending", model.PendingOrders.ToString());
                            AddRow(table, "Processing", model.ProcessingOrders.ToString());
                            AddRow(table, "Shipped", model.ShippedOrders.ToString());
                            AddRow(table, "Delivered", model.DeliveredOrders.ToString());
                            AddRow(table, "Cancelled", model.CancelledOrders.ToString());
                            AddRow(table, "Total Orders", model.TotalOrders.ToString());
                        });

                        // Stock movement summary
                        column.Item().Text("Stock Movement Summary")
                            .FontSize(13).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                            });

                            AddHeader(table, "Movement Type", "Number of Movements");

                            AddRow(table, "Inbound", model.InboundMovements.ToString());
                            AddRow(table, "Outbound", model.OutboundMovements.ToString());
                            AddRow(table, "Adjustment", model.AdjustmentMovements.ToString());
                            AddRow(table, "Total Movements", model.TotalStockMovements.ToString());
                        });

                        // Inventory details
                        column.Item().Text("Inventory Details")
                            .FontSize(13).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                            });

                            AddHeader(
                                table,
                                "Product",
                                "SKU",
                                "On-Hand",
                                "Reserved",
                                "Available");

                            foreach (var item in model.InventoryItems)
                            {
                                AddRow(
                                    table,
                                    item.WarehouseProduct.Name,
                                    item.WarehouseProduct.Sku,
                                    item.OnHandQuantity.ToString(),
                                    item.ReservedQuantity.ToString(),
                                    item.AvailableQuantity.ToString());
                            }
                        });

                        // Recent orders
                        column.Item().Text("Recent Orders")
                            .FontSize(13).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                            });

                            AddHeader(
                                table,
                                "Order Number",
                                "Customer",
                                "Total",
                                "Status");

                            foreach (var order in model.RecentOrders)
                            {
                                AddRow(
                                    table,
                                    order.OrderNumber,
                                    order.CustomerName,
                                    $"{order.Total:N2} {order.Currency}",
                                    order.Status);
                            }
                        });
                    });

                page.Footer()
                    .AlignCenter()
                    .Text("Warehouse Management System - Generated Report")
                    .FontSize(8)
                    .FontColor(Colors.Grey.Darken1);
            });
        });

        var pdfBytes = document.GeneratePdf();

        var fileName = $"Warehouse-Report-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";

        return File(pdfBytes, "application/pdf", fileName);
    }

    private async Task<WarehouseReportViewModel> GetReportDataAsync()
    {
        return new WarehouseReportViewModel
        {
            TotalProducts = await _context.Products.CountAsync(),

            TotalOnHandUnits = await _context.Inventories
                .SumAsync(i => (int?)i.OnHandQuantity) ?? 0,

            TotalReservedUnits = await _context.Inventories
                .SumAsync(i => (int?)i.ReservedQuantity) ?? 0,

            TotalAvailableUnits = await _context.Inventories
                .SumAsync(i => (int?)(i.OnHandQuantity - i.ReservedQuantity)) ?? 0,

            LowStockProducts = await _context.Inventories.CountAsync(
                i => i.OnHandQuantity - i.ReservedQuantity > 0 &&
                     i.OnHandQuantity - i.ReservedQuantity <= 5),

            OutOfStockProducts = await _context.Inventories.CountAsync(
                i => i.OnHandQuantity - i.ReservedQuantity <= 0),

            TotalOrders = await _context.Orders.CountAsync(),

            PendingOrders = await _context.Orders.CountAsync(
                o => o.Status == "Pending"),

            ProcessingOrders = await _context.Orders.CountAsync(
                o => o.Status == "Accepted" || o.Status == "Packing"),

            ShippedOrders = await _context.Orders.CountAsync(
                o => o.Status == "Shipped"),

            DeliveredOrders = await _context.Orders.CountAsync(
                o => o.Status == "Delivered"),

            CancelledOrders = await _context.Orders.CountAsync(
                o => o.Status == "Cancelled"),

            TotalStockMovements = await _context.StockMovements.CountAsync(),

            InboundMovements = await _context.StockMovements.CountAsync(
                m => m.MovementType == "Inbound"),

            OutboundMovements = await _context.StockMovements.CountAsync(
                m => m.MovementType == "Outbound"),

            AdjustmentMovements = await _context.StockMovements.CountAsync(
                m => m.MovementType == "Adjustment"),

            OrderStatusLabels = ["Pending", "Processing", "Shipped", "Delivered", "Cancelled"],

            OrderStatusValues =
            [
                await _context.Orders.CountAsync(o => o.Status == "Pending"),
                await _context.Orders.CountAsync(o => o.Status == "Accepted" || o.Status == "Packing"),
                await _context.Orders.CountAsync(o => o.Status == "Shipped"),
                await _context.Orders.CountAsync(o => o.Status == "Delivered"),
                await _context.Orders.CountAsync(o => o.Status == "Cancelled")
            ],

            StockMovementLabels = ["Inbound", "Outbound", "Adjustment"],

            StockMovementValues =
            [
                await _context.StockMovements.CountAsync(m => m.MovementType == "Inbound"),
                await _context.StockMovements.CountAsync(m => m.MovementType == "Outbound"),
                await _context.StockMovements.CountAsync(m => m.MovementType == "Adjustment")
            ],

            InventoryItems = await _context.Inventories
                .Include(i => i.WarehouseProduct)
                .AsNoTracking()
                .OrderBy(i => i.OnHandQuantity - i.ReservedQuantity)
                .Take(10)
                .ToListAsync(),

            RecentOrders = await _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(10)
                .ToListAsync(),

            RecentStockMovements = await _context.StockMovements
                .Include(m => m.WarehouseProduct)
                .AsNoTracking()
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(10)
                .ToListAsync()
        };
    }

    private static void AddHeader(
        TableDescriptor table,
        params string[] headers)
    {
        foreach (var header in headers)
        {
            table.Cell()
                .Element(HeaderCellStyle)
                .Text(header)
                .Bold()
                .FontColor(Colors.White);
        }
    }

    private static void AddRow(
        TableDescriptor table,
        params string[] values)
    {
        foreach (var value in values)
        {
            table.Cell()
                .Element(BodyCellStyle)
                .Text(value ?? string.Empty);
        }
    }

    private static IContainer HeaderCellStyle(IContainer container)
    {
        return container
            .Background(Colors.Blue.Darken3)
            .Padding(5);
    }

    private static IContainer BodyCellStyle(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(5);
    }
}
