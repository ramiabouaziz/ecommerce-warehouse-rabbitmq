using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OnlineStore.Web.TagHelpers;

/// <summary>Displays the current local photo for legacy order image snapshots without changing order data.</summary>
[HtmlTargetElement("img", Attributes = "nova-product-photo")]
public sealed partial class ProductPhotoTagHelper(IWebHostEnvironment environment) : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.Attributes.RemoveAll("nova-product-photo");
        if (!output.Attributes.TryGetAttribute("src", out var attribute)) return;
        var original = attribute.Value?.ToString();
        if (original is null || !LegacyProductPath().IsMatch(original)) return;
        var photo = Path.ChangeExtension(original, ".webp");
        if (environment.WebRootFileProvider.GetFileInfo(photo.TrimStart('/')).Exists)
            output.Attributes.SetAttribute("src", photo);
    }

    [GeneratedRegex(@"^/assets/products/[a-z0-9]+(?:-[a-z0-9]+)*\.svg$", RegexOptions.CultureInvariant)]
    private static partial Regex LegacyProductPath();
}
