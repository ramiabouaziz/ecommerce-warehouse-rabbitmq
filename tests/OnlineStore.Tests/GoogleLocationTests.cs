using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineStore.Web.Controllers;
using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;

namespace OnlineStore.Tests;

public sealed class GoogleLocationTests
{
    [Theory]
    [InlineData("Google", "true", "customer@gmail.com", true)]
    [InlineData("Google", "True", "customer@gmail.com", true)]
    [InlineData("Google", "false", "customer@gmail.com", false)]
    [InlineData("Other", "true", "customer@gmail.com", false)]
    [InlineData("Google", "true", "Name <customer@gmail.com>", false)]
    [InlineData("Google", "", "customer@gmail.com", false)]
    public void Only_verified_google_email_claims_are_accepted(string provider, string verified, string email, bool accepted)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Email, email), new Claim(GoogleIdentity.VerifiedEmailClaim, verified) }));
        var info = new ExternalLoginInfo(principal, provider, "provider-id", "Google");
        Assert.Equal(accepted, GoogleIdentity.VerifiedEmail(info) is not null);
        Assert.Null(GoogleIdentity.VerifiedEmail(null));
    }

    private const string AddressJson = """
        {"results":[{"addressComponents":[
          {"longText":"10","types":["street_number"]},
          {"longText":"Test Street","types":["route"]},
          {"longText":"Beirut","types":["locality","political"]},
          {"longText":"Beirut Governorate","types":["administrative_area_level_1"]},
          {"longText":"Lebanon","types":["country"]}
        ]}]}
        """;

    [Fact] public async Task Geocoder_uses_a_header_key_and_maps_structured_address_without_inventing_postcode()
    {
        using var handler = new Reply(AddressJson);
        using var http = new HttpClient(handler);
        var service = new GoogleGeocoder(http, Options.Create(new GoogleMapsOptions { Enabled = true, ApiKey = "test-only-key" }));
        var result = await service.LookupAsync(33.89, 35.5, TestContext.Current.CancellationToken);
        Assert.Equal(new SuggestedAddress("10 Test Street", "Beirut", "Beirut Governorate", "", "Lebanon"), result);
        Assert.Equal("geocode.googleapis.com", handler.Uri!.Host);
        Assert.DoesNotContain("test-only-key", handler.Uri.ToString());
        Assert.Contains("33.890000,35.500000", handler.Uri.ToString());
        Assert.Equal("test-only-key", handler.Key);
        Assert.Equal("results.addressComponents", handler.Mask);
    }

    [Theory]
    [InlineData("{\"results\":[]}")]
    [InlineData("{\"results\":[{\"addressComponents\":[{\"longText\":\"Lebanon\",\"types\":[\"country\"]}]}]}")]
    public async Task No_results_or_country_only_results_do_not_become_shipping_addresses(string json)
    {
        using var handler = new Reply(json); using var http = new HttpClient(handler);
        Assert.Null(await new GoogleGeocoder(http, Configured()).LookupAsync(0, 0, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(double.NaN, 20)]
    [InlineData(91, 20)]
    [InlineData(20, 181)]
    [InlineData(20, double.PositiveInfinity)]
    public async Task Invalid_coordinates_never_reach_google(double lat, double lng)
    {
        using var handler = new Reply(AddressJson); using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new GoogleGeocoder(http, Configured()).LookupAsync(lat, lng, TestContext.Current.CancellationToken));
        Assert.Null(handler.Uri);
    }

    [Fact] public async Task Provider_errors_are_reported_without_returning_provider_details()
    {
        var controller = new LocationController(new GeocoderStub { Fail = true }, Configured(), NullLogger<LocationController>.Instance);
        var result = Assert.IsType<ObjectResult>(await controller.Address(new LocationLookupVm { Latitude = 33, Longitude = 35 }, TestContext.Current.CancellationToken));
        Assert.Equal(503, result.StatusCode);
        Assert.DoesNotContain("private-test-value", System.Text.Json.JsonSerializer.Serialize(result.Value));
    }

    [Fact] public async Task Disabled_or_invalid_lookup_does_not_call_provider()
    {
        var stub = new GeocoderStub();
        var controller = new LocationController(stub, Options.Create(new GoogleMapsOptions()), NullLogger<LocationController>.Instance);
        Assert.IsType<BadRequestObjectResult>(await controller.Address(null, TestContext.Current.CancellationToken));
        var result = Assert.IsType<ObjectResult>(await controller.Address(new LocationLookupVm { Latitude = 33, Longitude = 35 }, TestContext.Current.CancellationToken));
        Assert.Equal(503, result.StatusCode);
        Assert.Equal(0, stub.Calls);
    }

    [Fact] public async Task Valid_lookup_returns_a_suggestion_and_never_saves_an_address()
    {
        var stub = new GeocoderStub();
        var controller = new LocationController(stub, Configured(), NullLogger<LocationController>.Instance);
        var result = Assert.IsType<JsonResult>(await controller.Address(new LocationLookupVm { Latitude = 33, Longitude = 35 }, TestContext.Current.CancellationToken));
        Assert.IsType<SuggestedAddress>(result.Value);
        Assert.Equal(1, stub.Calls);
    }

    private static IOptions<GoogleMapsOptions> Configured() => Options.Create(new GoogleMapsOptions { Enabled = true, ApiKey = "test-only-key" });
    private sealed class GeocoderStub : IGoogleGeocoder
    {
        public int Calls { get; private set; }
        public bool Fail { get; init; }
        public Task<SuggestedAddress?> LookupAsync(double lat, double lng, CancellationToken ct)
        {
            Calls++;
            return Fail ? Task.FromException<SuggestedAddress?>(new HttpRequestException("private-test-value"))
                : Task.FromResult<SuggestedAddress?>(new SuggestedAddress("Test Street", "Beirut", "Beirut", "", "Lebanon"));
        }
    }
    private sealed class Reply(string json) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public string? Key { get; private set; }
        public string? Mask { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Uri = request.RequestUri; Key = request.Headers.GetValues("X-Goog-Api-Key").Single(); Mask = request.Headers.GetValues("X-Goog-FieldMask").Single();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
