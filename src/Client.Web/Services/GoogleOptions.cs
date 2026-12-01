namespace OnlineStore.Web.Services;

public sealed class GoogleSignInOptions
{
    public bool Enabled { get; set; }
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}

public sealed class GoogleMapsOptions
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(ApiKey);
}
