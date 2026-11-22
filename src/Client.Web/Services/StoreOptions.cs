namespace OnlineStore.Web.Services;
public sealed class StoreOptions
{
    public string Name { get; set; } = "NOVA";
    public string Currency { get; set; } = "USD";
    public decimal TaxRate { get; set; } = 0.05m;
    public decimal StandardShipping { get; set; } = 6m;
    public decimal ExpressShipping { get; set; } = 12m;
    public decimal FreeShippingThreshold { get; set; } = 100m;
}
public sealed class StoreException(string message) : Exception(message) { }
