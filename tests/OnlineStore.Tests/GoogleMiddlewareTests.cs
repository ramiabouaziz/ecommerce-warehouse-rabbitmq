using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Web.Services;

namespace OnlineStore.Tests;

public sealed class GoogleMiddlewareTests
{
    [Theory]
    [InlineData("\"email_verified\":true", true)]
    [InlineData("\"email_verified\":\"true\"", true)]
    [InlineData("\"email_verified\":false", false)]
    [InlineData("\"email_verified\":null", false)]
    [InlineData("\"email_verified\":\"invalid\"", false)]
    [InlineData("\"verified_email\":true", false)]
    public async Task Google_v3_response_survives_the_real_oauth_callback_and_external_cookie(string verification, bool accepted)
    {
        // Only Google's backchannel is simulated. State, PKCE, correlation and external cookies
        // are handled by the real ASP.NET Core middleware; no Google account or database is used.
        using var replies = new GoogleReplies(verification);
        using var backchannel = new HttpClient(replies);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddAuthentication()
            .AddCookie(IdentityConstants.ExternalScheme)
            .AddGoogle(options =>
            {
                options.ClientId = "test.apps.googleusercontent.com";
                options.ClientSecret = "test-only-secret";
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.Backchannel = backchannel;
                options.SaveTokens = false;
                GoogleIdentity.ConfigureClaims(options);
            });
        using var provider = services.BuildServiceProvider();

        using var challengeScope = provider.CreateScope();
        var challenge = Context(challengeScope.ServiceProvider, "/Google/SignIn");
        await challenge.ChallengeAsync("Google", new AuthenticationProperties { RedirectUri = "/Google/Callback" });
        var authorization = new Uri(challenge.Response.Headers.Location.ToString());
        Assert.Equal("accounts.google.com", authorization.Host);
        var query = QueryHelpers.ParseQuery(authorization.Query);
        Assert.Equal("S256", query["code_challenge_method"].ToString());

        using var callbackScope = provider.CreateScope();
        var callback = Context(callbackScope.ServiceProvider, "/signin-google");
        callback.Request.QueryString = QueryString.Create(new Dictionary<string, string?>
        {
            ["code"] = "test-only-code", ["state"] = query["state"].ToString()
        });
        callback.Request.Headers.Cookie = Cookies(challenge);
        var handler = await callback.RequestServices.GetRequiredService<IAuthenticationHandlerProvider>()
            .GetHandlerAsync(callback, "Google");
        Assert.True(await Assert.IsAssignableFrom<IAuthenticationRequestHandler>(handler).HandleRequestAsync());
        Assert.Equal("/Google/Callback", callback.Response.Headers.Location.ToString());
        Assert.True(replies.TokenExchanged);
        Assert.True(replies.UserInfoRead);

        using var externalScope = provider.CreateScope();
        var external = Context(externalScope.ServiceProvider, "/Google/Callback");
        external.Request.Headers.Cookie = Cookies(callback);
        var ticket = await external.AuthenticateAsync(IdentityConstants.ExternalScheme);
        Assert.True(ticket.Succeeded);
        Assert.Empty(ticket.Properties!.GetTokens());
        var subject = ticket.Principal!.FindFirstValue(ClaimTypes.NameIdentifier);
        Assert.Equal("test-google-subject", subject);
        var info = new ExternalLoginInfo(ticket.Principal, "Google", subject!, "Google");
        Assert.Equal(accepted ? "customer@example.com" : null, GoogleIdentity.VerifiedEmail(info));
    }

    private static DefaultHttpContext Context(IServiceProvider services, string path)
    {
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("localhost", 7143);
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static string Cookies(HttpContext context) => string.Join("; ",
        context.Response.Headers.SetCookie.Select(value => value!.Split(';')[0]));

    private sealed class GoogleReplies(string verification) : HttpMessageHandler
    {
        public bool TokenExchanged { get; private set; }
        public bool UserInfoRead { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string json;
            if (request.RequestUri!.AbsoluteUri == GoogleDefaults.TokenEndpoint)
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                var body = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
                Assert.Equal("test-only-code", body["code"].ToString());
                Assert.False(string.IsNullOrWhiteSpace(body["code_verifier"].ToString()));
                TokenExchanged = true;
                json = """{"access_token":"test-only-access-token","token_type":"Bearer","expires_in":3600}""";
            }
            else
            {
                Assert.Equal(GoogleDefaults.UserInformationEndpoint, request.RequestUri.AbsoluteUri);
                Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
                Assert.Equal("test-only-access-token", request.Headers.Authorization.Parameter);
                UserInfoRead = true;
                json = "{\"sub\":\"test-google-subject\",\"email\":\"customer@example.com\",\"name\":\"Test Customer\"," + verification + "}";
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
