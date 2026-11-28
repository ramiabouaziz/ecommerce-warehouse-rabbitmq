using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Warehouse.Web.ViewModels;

// The product form, used for both create and edit. The length limits match what the store
// accepts, so a product that passes here will not be rejected by the store later.
public class ProductFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    [StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    [RegularExpression(@"^[A-Za-z0-9._-]+$",
        ErrorMessage = "Use letters, numbers, dots, dashes or underscores only.")]
    public string Sku { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Brand { get; set; }

    [Required(ErrorMessage = "Please choose a category.")]
    public Guid? CategoryId { get; set; }

    [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000.")]
    public decimal Price { get; set; }

    [StringLength(3000)]
    public string? Description { get; set; }

    [StringLength(2000)]
    public string? Specifications { get; set; }

    [Required]
    [StringLength(500)]
    public string ImageUrl { get; set; } = "/assets/products/fallback.svg";

    public bool IsActive { get; set; } = true;

    public List<SelectListItem> Categories { get; set; } = [];

    // The store only accepts images from its own /assets/ folder or from an HTTPS link.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var isLocal = ImageUrl.StartsWith("/assets/", StringComparison.Ordinal)
                      && !ImageUrl.Contains("..");

        var isHttps = Uri.TryCreate(ImageUrl, UriKind.Absolute, out var uri)
                      && uri.Scheme == Uri.UriSchemeHttps;

        if (!isLocal && !isHttps)
        {
            yield return new ValidationResult(
                "The image must be a local /assets/ path or an HTTPS link.",
                [nameof(ImageUrl)]);
        }
    }
}
