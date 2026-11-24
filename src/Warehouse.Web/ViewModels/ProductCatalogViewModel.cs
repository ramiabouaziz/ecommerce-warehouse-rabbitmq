
using Warehouse.Web.Models;

namespace Warehouse.Web.ViewModels;

public class ProductCatalogViewModel
{
    public List<WarehouseProduct> Products { get; set; } = [];

    public string? Search { get; set; }

    public int CurrentPage { get; set; }

    public int TotalPages { get; set; }

    public int TotalProducts { get; set; }

    public bool HasPreviousPage => CurrentPage > 1;

    public bool HasNextPage => CurrentPage < TotalPages;
}
