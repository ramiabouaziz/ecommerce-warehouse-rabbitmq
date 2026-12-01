using System.Text.Json;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace OnlineStore.Web.Controllers;

[Authorize(Roles = "Customer")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class LocationController(IGoogleGeocoder geocoder, IOptions<GoogleMapsOptions> options, ILogger<LocationController> logger) : Controller
{
    [HttpPost, EnableRateLimiting("location")]
    public async Task<IActionResult> Address([FromBody] LocationLookupVm? model, CancellationToken ct)
    {
        if (!ModelState.IsValid || model is null || model.Latitude is not { } lat || model.Longitude is not { } lng
            || !double.IsFinite(lat) || !double.IsFinite(lng) || lat is < -90 or > 90 || lng is < -180 or > 180)
            return BadRequest(new { message = "The location could not be read. Please enter your address manually." });
        if (!options.Value.IsConfigured) return StatusCode(503, new { message = "Location lookup is unavailable. Please enter your address manually." });
        try
        {
            var address = await geocoder.LookupAsync(lat, lng, ct);
            return address is null ? NotFound(new { message = "No street address was found nearby. Please enter your address manually." }) : Json(address);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            // Exception messages and provider bodies may contain coordinates or credentials.
            logger.LogWarning("Location lookup failed ({FailureType}).", ex.GetType().Name);
            return StatusCode(503, new { message = "We couldn't look up this location. Please enter your address manually or try again later." });
        }
    }
}
