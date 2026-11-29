using Microsoft.EntityFrameworkCore;
using Warehouse.Web.Data;
using Warehouse.Web.Models;

namespace Warehouse.Web.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly WarehouseDbContext _context;

    public OrderRepository(WarehouseDbContext context)
    {
        _context = context;
    }

    public Task<List<WarehouseOrder>> SearchAsync(string? search, string? status)
    {
        var query = _context.Orders
            .Include(o => o.Items)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(o =>
                o.OrderNumber.Contains(search) ||
                o.CustomerName.Contains(search) ||
                o.CustomerEmail.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return query
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();
    }

    public Task<WarehouseOrder?> GetWithItemsAsync(int id)
    {
        return _context.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public Task<int> CountAsync(string? status = null)
    {
        return status == null
            ? _context.Orders.CountAsync()
            : _context.Orders.CountAsync(o => o.Status == status);
    }
}
