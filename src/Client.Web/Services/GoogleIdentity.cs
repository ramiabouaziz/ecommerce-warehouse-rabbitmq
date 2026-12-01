using System.Net.Mail;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;

namespace OnlineStore.Web.Services;

public static class GoogleIdentity
{
    public const string VerifiedEmailClaim = "nova:google:email_verified";

    public static void ConfigureClaims(GoogleOptions options)
    {
        // The middleware uses Google's v3 userinfo endpoint; verified_email is the old v2 name.
        options.ClaimActions.MapJsonKey(VerifiedEmailClaim, "email_verified");
    }

    public static string? VerifiedEmail(ExternalLoginInfo? info)
    {
        // Only claims from the middleware's protected external cookie are accepted.
        // Matching an email alone never links an existing NOVA account.
        if (info?.LoginProvider != "Google" || string.IsNullOrWhiteSpace(info.ProviderKey)
            || !string.Equals(info.Principal.FindFirstValue(VerifiedEmailClaim), "true", StringComparison.OrdinalIgnoreCase)) return null;
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        return email is { Length: <= 256 } && MailAddress.TryCreate(email, out var address) && address.Address == email ? email : null;
    }
}
