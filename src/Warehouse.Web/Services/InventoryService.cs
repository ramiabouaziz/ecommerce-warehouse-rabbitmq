using Microsoft.AspNetCore.Mvc.Rendering;
using Shared.Contracts;
using Warehouse.Web.Messaging;
using Warehouse.Web.Models;
using Warehouse.Web.Repositories;
using Warehouse.Web.ViewModels;

namespace Warehouse.Web.Services;

// Outcome of a stock operation. If it failed, Field says which form field the
// message belongs to (an empty Field means the form as a whole).
public record StockOperationResult(bool Succeeded, string Field = "", string Error = "");

// Stock levels, the movement history, and the rules for receiving, removing and adjusting stock.
public class InventoryService
{
    private readonly IInventoryRepository _inventory;
    private readonly OutboxStager _outbox;

    public InventoryService(IInventoryRepository inventory, OutboxStager outbox)
    {
        _inventory = inventory;
        _outbox = outbox;
    }

    public async Task<InventoryListViewModel> GetInventoryPageAsync(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
        }

        var inventories = await _inventory.SearchInventoryAsync(search);

        return new InventoryListViewModel
        {
            Inventories = inventories,
            Search = search,
            TotalProducts = inventories.Count,
            LowStockProducts = inventories.Count(i =>
                i.AvailableQuantity > 0 &&
                i.AvailableQuantity <= 5),
            OutOfStockProducts = inventories.Count(i =>
                i.AvailableQuantity <= 0),
            TotalOnHand = inventories.Sum(i => i.OnHandQuantity),
            TotalReserved = inventories.Sum(i => i.ReservedQuantity),
            TotalAvailable = inventories.Sum(i => i.AvailableQuantity)
        };
    }

    public async Task<StockMovementListViewModel> GetMovementsPageAsync(
        string? search, string? movementType, DateTime? fromDate, DateTime? toDate)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
        }

        var movements = await _inventory.SearchMovementsAsync(
            search, movementType, fromDate, toDate);

        return new StockMovementListViewModel
        {
            Movements = movements,
            Search = search,
            MovementType = movementType,
            FromDate = fromDate,
            ToDate = toDate,
            TotalMovements = movements.Count,
            InboundMovements = movements.Count(m => m.MovementType == "Inbound"),
            OutboundMovements = movements.Count(m => m.MovementType == "Outbound"),
            AdjustmentMovements = movements.Count(m => m.MovementType == "Adjustment")
        };
    }

    // Fills the product drop-down of the stock form.
    public async Task FillProductsAsync(StockUpdateViewModel model)
    {
        var products = await _inventory.GetProductOptionsAsync();

        model.Products = products
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name + " (" + p.Sku + ")"
            })
            .ToList();
    }

    public async Task<StockOperationResult> ApplyAsync(StockUpdateViewModel model)
    {
        if (model.Operation != "Inbound" &&
            model.Operation != "Outbound" &&
            model.Operation != "Adjustment")
        {
            return new StockOperationResult(false, nameof(model.Operation), "Invalid stock operation.");
        }

        if (model.Operation == "Adjustment" &&
            model.AdjustmentDirection != "Increase" &&
            model.AdjustmentDirection != "Decrease")
        {
            return new StockOperationResult(
                false, nameof(model.AdjustmentDirection), "Invalid adjustment direction.");
        }

        var quantityChange = model.Operation switch
        {
            "Inbound" => model.Quantity,
            "Outbound" => -model.Quantity,
            "Adjustment" when model.AdjustmentDirection == "Increase" => model.Quantity,
            "Adjustment" when model.AdjustmentDirection == "Decrease" => -model.Quantity,
            _ => 0
        };

        var inventory = await _inventory.GetForUpdateAsync(model.WarehouseProductId);

        if (inventory == null)
        {
            if (!await _inventory.ProductExistsAsync(model.WarehouseProductId))
            {
                return new StockOperationResult(
                    false, nameof(model.WarehouseProductId), "Selected product was not found.");
            }

            if (quantityChange < 0)
            {
                return new StockOperationResult(
                    false, "", "An inventory record must exist before stock can be removed.");
            }

            inventory = new Inventory
            {
                WarehouseProductId = model.WarehouseProductId,
                OnHandQuantity = 0,
                ReservedQuantity = 0,
                LastUpdatedUtc = DateTime.UtcNow
            };

            _inventory.AddInventory(inventory);
        }

        var newOnHand = inventory.OnHandQuantity + quantityChange;

        // Stock that is reserved for orders can never be removed.
        if (newOnHand < inventory.ReservedQuantity)
        {
            return new StockOperationResult(
                false, "", "The operation cannot reduce stock below the reserved quantity.");
        }

        inventory.OnHandQuantity = newOnHand;
        inventory.LastUpdatedUtc = DateTime.UtcNow;

        // Tell the store the new available quantity (an absolute number with a rising version).
        var clientProductId = await _inventory.GetClientProductIdAsync(model.WarehouseProductId);

        inventory.StockVersion = Math.Max(inventory.StockVersion, 1) + 1;

        _outbox.Stage(new StockChangedMessage
        {
            CorrelationId = clientProductId!.Value,
            ProductId = clientProductId.Value,
            AvailableQuantity = inventory.AvailableQuantity,
            StockVersion = inventory.StockVersion
        });

        _inventory.AddMovement(new StockMovement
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

        // The stock change, the movement and the outbox message are saved together.
        await _inventory.SaveChangesAsync();

        return new StockOperationResult(true);
    }
}
