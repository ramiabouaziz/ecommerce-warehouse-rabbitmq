using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.WebUtilities;

namespace OnlineStore.Web.Services;

public sealed class EmailOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string From { get; set; } = "hello@nova.example";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
    public bool UsesSmtp => !string.IsNullOrWhiteSpace(Host);

    public bool IsValid(bool development)
    {
        if (!UsesSmtp) return development;
        var loopback = Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(Host, out var address) && IPAddress.IsLoopback(address));
        if (Uri.CheckHostName(Host) == UriHostNameType.Unknown || Port is < 1 or > 65535) return false;
        // Anonymous/plain SMTP is reserved for a loopback test server in Development.
        if (!(development && loopback) && (!EnableSsl || string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(Password))) return false;
        if (!MailAddress.TryCreate(From, out var from) || from.Address != From) return false;
        return Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var origin)
            && origin.Scheme == Uri.UriSchemeHttps && origin.UserInfo.Length == 0
            && origin.Query.Length == 0 && origin.Fragment.Length == 0
            && (development || !origin.IsLoopback);
    }

    public string ResetLink(string email, string token) => QueryHelpers.AddQueryString(
        PublicBaseUrl.TrimEnd('/') + "/Account/ResetPassword",
        new Dictionary<string, string?> { ["email"] = email, ["token"] = token });
}
