using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

// Total units across all products.
public record StockTotals(int OnHand, int Reserved, int Available);

// A product as shown in a drop-down.
public record ProductOption(int Id, string Name, string Sku);

// Everything about stock levels and stock movements, as database queries.
public interface IInventoryRepository
{
    Task<List<Inventory>> SearchInventoryAsync(string? search);

    Task<List<StockMovement>> SearchMovementsAsync(
        string? search, string? movementType, DateTime? fromDate, DateTime? toDate);

    Task<List<StockMovement>> GetRecentMovementsAsync(int count);

    Task<StockTotals> GetTotalsAsync();

    // Low stock means 1 to 5 units available. Out of stock means none or fewer.
    Task<int> CountLowStockAsync();

    Task<int> CountOutOfStockAsync();

    // Tracked copy of a product's stock row, used when the caller will change it.
    Task<Inventory?> GetForUpdateAsync(int productId);

    Task<bool> ProductExistsAsync(int productId);

    Task<Guid?> GetClientProductIdAsync(int productId);

    Task<List<ProductOption>> GetProductOptionsAsync();

    void AddInventory(Inventory inventory);

    void AddMovement(StockMovement movement);

    Task SaveChangesAsync();
}
