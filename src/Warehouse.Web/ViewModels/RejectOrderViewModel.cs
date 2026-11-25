using System.ComponentModel.DataAnnotations;

namespace Warehouse.Web.ViewModels;

public class RejectOrderViewModel
{
    [Required]
    public int OrderId { get; set; }

    [Required(ErrorMessage = "Please provide a rejection reason.")]
    [StringLength(250, MinimumLength = 5,
        ErrorMessage = "The reason must contain between 5 and 250 characters.")]
    public string Reason { get; set; } = string.Empty;
}
