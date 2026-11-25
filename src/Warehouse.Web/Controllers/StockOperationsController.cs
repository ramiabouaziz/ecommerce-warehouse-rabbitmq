
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Warehouse.Web.Data;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Controllers;

[Authorize]
public class StockOperationsController : Controller
{
    private readonly WarehouseDbContext _context;
    private readonly OutboxStager _outbox;

    public StockOperationsController(WarehouseDbContext context, OutboxStager outbox)
    {
        _context = context;
        _outbox = outbox;
    }

    [HttpGet]
    public async Task<IActionResult> Receive(int? productId)
    {
        var model = new StockUpdateViewModel
        {
            WarehouseProductId = productId ?? 0,
            Operation = "Inbound",
            AdjustmentDirection = "Increase"
        };

        await LoadProductsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(StockUpdateViewModel model)
    {
        if (model.Operation != "Inbound" &&
            model.Operation != "Outbound" &&
            model.Operation != "Adjustment")
        {
            ModelState.AddModelError(
                nameof(model.Operation),
                "Invalid stock operation.");
        }

        if (model.Operation == "Adjustment" &&
            model.AdjustmentDirection != "Increase" &&
            model.AdjustmentDirection != "Decrease")
        {
            ModelState.AddModelError(
                nameof(model.AdjustmentDirection),
                "Invalid adjustment direction.");
        }

        if (!ModelState.IsValid)
        {
            await LoadProductsAsync(model);
            return View(model);
        }

        var quantityChange = model.Operation switch
        {
            "Inbound" => model.Quantity,
            "Outbound" => -model.Quantity,
            "Adjustment" when model.AdjustmentDirection == "Increase"
                => model.Quantity,
            "Adjustment" when model.AdjustmentDirection == "Decrease"
                => -model.Quantity,
            _ => 0
        };

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var inventory = await _context.Inventories
            .FirstOrDefaultAsync(i =>
                i.WarehouseProductId == model.WarehouseProductId);

        if (inventory == null)
        {
            var productExists = await _context.Products
                .AnyAsync(p => p.Id == model.WarehouseProductId);

            if (!productExists)
            {
                ModelState.AddModelError(
                    nameof(model.WarehouseProductId),
                    "Selected product was not found.");

                await LoadProductsAsync(model);
                return View(model);
            }

            if (quantityChange < 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "An inventory record must exist before stock can be removed.");

                await LoadProductsAsync(model);
                return View(model);
            }

            inventory = new Inventory
            {
                WarehouseProductId = model.WarehouseProductId,
                OnHandQuantity = 0,
                ReservedQuantity = 0,
                LastUpdatedUtc = DateTime.UtcNow
            };

            _context.Inventories.Add(inventory);
        }

        var newOnHand = inventory.OnHandQuantity + quantityChange;

        if (newOnHand < inventory.ReservedQuantity)
        {
            ModelState.AddModelError(
                string.Empty,
                "The operation cannot reduce stock below the reserved quantity.");

            await LoadProductsAsync(model);
            return View(model);
        }

        inventory.OnHandQuantity = newOnHand;
        inventory.LastUpdatedUtc = DateTime.UtcNow;

        // Tell the store the new available quantity (an absolute number with a rising version).
        var clientProductId = await _context.Products
            .Where(p => p.Id == model.WarehouseProductId)
            .Select(p => p.ClientProductId)
            .FirstAsync();

        inventory.StockVersion = Math.Max(inventory.StockVersion, 1) + 1;

        _outbox.Stage(new StockChangedMessage
        {
            CorrelationId = clientProductId,
            ProductId = clientProductId,
            AvailableQuantity = inventory.AvailableQuantity,
            StockVersion = inventory.StockVersion
        });

        _context.StockMovements.Add(new StockMovement
        {
            WarehouseProductId = model.WarehouseProductId,
            MovementType = model.Operation,
            Quantity = quantityChange,
            Reason = model.Reason.Trim(),
            Reference = string.IsNullOrWhiteSpace(model.Reference)
                ? null
                : model.Reference.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Stock operation completed successfully.";

        return RedirectToAction("Index", "Inventory");
    }

    private async Task LoadProductsAsync(StockUpdateViewModel model)
    {
        model.Products = await _context.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name + " (" + p.Sku + ")"
            })
            .ToListAsync();
    }
}
