
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class StockMovementsController : Controller
{
    private readonly WarehouseDbContext _context;

    public StockMovementsController(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? movementType,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = _context.StockMovements
            .Include(m => m.WarehouseProduct)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(m =>
                m.WarehouseProduct.Name.Contains(search) ||
                m.WarehouseProduct.Sku.Contains(search) ||
                m.Reason.Contains(search) ||
                (m.Reference != null && m.Reference.Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            query = query.Where(m =>
                m.MovementType == movementType);
        }

        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;

            query = query.Where(m =>
                m.CreatedAtUtc >= startDate);
        }

        if (toDate.HasValue)
        {
            var endDateExclusive = toDate.Value.Date.AddDays(1);

            query = query.Where(m =>
                m.CreatedAtUtc < endDateExclusive);
        }

        var movements = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync();

        var model = new StockMovementListViewModel
        {
            Movements = movements,
            Search = search,
            MovementType = movementType,
            FromDate = fromDate,
            ToDate = toDate,
            TotalMovements = movements.Count,
            InboundMovements = movements.Count(m =>
                m.MovementType == "Inbound"),
            OutboundMovements = movements.Count(m =>
                m.MovementType == "Outbound"),
            AdjustmentMovements = movements.Count(m =>
                m.MovementType == "Adjustment")
        };

        return View(model);
    }
}
