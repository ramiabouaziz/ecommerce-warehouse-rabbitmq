using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly WarehouseDbContext _context;

    public InventoryRepository(WarehouseDbContext context)
    {
        _context = context;
    }

    public Task<List<Inventory>> SearchInventoryAsync(string? search)
    {
        var query = _context.Inventories
            .Include(i => i.WarehouseProduct)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(i =>
                i.WarehouseProduct.Name.Contains(search) ||
                i.WarehouseProduct.Sku.Contains(search) ||
                i.WarehouseProduct.Brand.Contains(search) ||
                i.WarehouseProduct.CategoryName.Contains(search));
        }

        return query
            .OrderBy(i => i.WarehouseProduct.Name)
            .ToListAsync();
    }

    public Task<List<StockMovement>> SearchMovementsAsync(
        string? search, string? movementType, DateTime? fromDate, DateTime? toDate)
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
            query = query.Where(m => m.MovementType == movementType);
        }

        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;

            query = query.Where(m => m.CreatedAtUtc >= startDate);
        }

        if (toDate.HasValue)
        {
            var endDateExclusive = toDate.Value.Date.AddDays(1);

            query = query.Where(m => m.CreatedAtUtc < endDateExclusive);
        }

        return query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync();
    }

    public Task<List<StockMovement>> GetRecentMovementsAsync(int count)
    {
        return _context.StockMovements
            .Include(m => m.WarehouseProduct)
            .AsNoTracking()
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(count)
            .ToListAsync();
    }

    public async Task<StockTotals> GetTotalsAsync()
    {
        var onHand = await _context.Inventories.SumAsync(i => (int?)i.OnHandQuantity) ?? 0;
        var reserved = await _context.Inventories.SumAsync(i => (int?)i.ReservedQuantity) ?? 0;
        var available = await _context.Inventories
            .SumAsync(i => (int?)(i.OnHandQuantity - i.ReservedQuantity)) ?? 0;

        return new StockTotals(onHand, reserved, available);
    }

    public Task<int> CountLowStockAsync()
    {
        return _context.Inventories.CountAsync(i =>
            i.OnHandQuantity - i.ReservedQuantity > 0 &&
            i.OnHandQuantity - i.ReservedQuantity <= 5);
    }

    public Task<int> CountOutOfStockAsync()
    {
        return _context.Inventories.CountAsync(i =>
            i.OnHandQuantity - i.ReservedQuantity <= 0);
    }

    public Task<Inventory?> GetForUpdateAsync(int productId)
    {
        return _context.Inventories
            .FirstOrDefaultAsync(i => i.WarehouseProductId == productId);
    }

    public Task<bool> ProductExistsAsync(int productId)
    {
        return _context.Products.AnyAsync(p => p.Id == productId);
    }

    public Task<Guid?> GetClientProductIdAsync(int productId)
    {
        return _context.Products
            .Where(p => p.Id == productId)
            .Select(p => (Guid?)p.ClientProductId)
            .FirstOrDefaultAsync();
    }

    public Task<List<ProductOption>> GetProductOptionsAsync()
    {
        return _context.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new ProductOption(p.Id, p.Name, p.Sku))
            .ToListAsync();
    }

    public void AddInventory(Inventory inventory)
    {
        _context.Inventories.Add(inventory);
    }

    public void AddMovement(StockMovement movement)
    {
        _context.StockMovements.Add(movement);
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }
}
