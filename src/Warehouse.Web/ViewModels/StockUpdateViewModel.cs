
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Warehouse.Web.ViewModels;

public class StockUpdateViewModel
{
    [Required]
    public int WarehouseProductId { get; set; }

    [Required]
    public string Operation { get; set; } = "Inbound";

    public string AdjustmentDirection { get; set; } = "Increase";

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

    [Required]
    [StringLength(250)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Reference { get; set; }

    public List<SelectListItem> Products { get; set; } = [];
}
