using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OnlineStore.Web.Services;

public interface IGoogleGeocoder
{
    Task<SuggestedAddress?> LookupAsync(double latitude, double longitude, CancellationToken ct);
}

public sealed class GoogleGeocoder(HttpClient http, IOptions<GoogleMapsOptions> options) : IGoogleGeocoder
{
    public async Task<SuggestedAddress?> LookupAsync(double latitude, double longitude, CancellationToken ct)
    {
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(latitude), "Invalid coordinates.");
        if (!options.Value.IsConfigured) throw new InvalidOperationException("Location lookup is not configured.");
        var coordinates = latitude.ToString("F6", CultureInfo.InvariantCulture) + "," + longitude.ToString("F6", CultureInfo.InvariantCulture);
        // A fixed Google endpoint, a header-only key and disabled redirects keep the secret server-side.
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://geocode.googleapis.com/v4/geocode/location/" + coordinates + "?languageCode=en");
        request.Headers.Add("X-Goog-Api-Key", options.Value.ApiKey);
        request.Headers.Add("X-Goog-FieldMask", "results.addressComponents");
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            throw new JsonException("Missing geocoding results.");
        foreach (var result in results.EnumerateArray())
        {
            if (!result.TryGetProperty("addressComponents", out var components) || components.ValueKind != JsonValueKind.Array) continue;
            var parts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var component in components.EnumerateArray())
            {
                if (!component.TryGetProperty("longText", out var text) || text.ValueKind != JsonValueKind.String
                    || !component.TryGetProperty("types", out var types) || types.ValueKind != JsonValueKind.Array) continue;
                foreach (var type in types.EnumerateArray())
                    if (type.ValueKind == JsonValueKind.String) parts.TryAdd(type.GetString()!, text.GetString()!);
            }
            string Part(params string[] names) => names.Select(x => parts.GetValueOrDefault(x, "")).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
            var route = Part("route", "premise");
            var country = Part("country");
            // City/country-only results are not a delivery address. Let the user enter it manually.
            if (string.IsNullOrWhiteSpace(route) || string.IsNullOrWhiteSpace(country)) continue;
            return new SuggestedAddress(string.Join(" ", new[] { Part("street_number"), route }.Where(x => x.Length > 0)),
                Part("locality", "postal_town", "sublocality_level_1", "administrative_area_level_2"),
                Part("administrative_area_level_1"), Part("postal_code"), country);
        }
        return null;
    }
}
