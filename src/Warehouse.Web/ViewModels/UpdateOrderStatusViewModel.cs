
using System.ComponentModel.DataAnnotations;

namespace Warehouse.Web.ViewModels;

public class UpdateOrderStatusViewModel
{
    [Required]
    public int OrderId { get; set; }

    [Required]
    public string Status { get; set; } = string.Empty;

    [StringLength(100)]
    public string? TrackingNumber { get; set; }
}
