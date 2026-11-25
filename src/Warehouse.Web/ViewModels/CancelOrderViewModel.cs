
using System.ComponentModel.DataAnnotations;

namespace Warehouse.Web.ViewModels;

public class CancelOrderViewModel
{
    [Required]
    public int OrderId { get; set; }

    [Required(ErrorMessage = "Please provide a cancellation reason.")]
    [StringLength(250, MinimumLength = 5,
        ErrorMessage = "The reason must contain between 5 and 250 characters.")]
    public string CancellationReason { get; set; } = string.Empty;
}
