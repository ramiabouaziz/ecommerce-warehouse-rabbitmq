using Microsoft.Extensions.Options;
namespace OnlineStore.Web.Services;
public static class Money
{
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    public static string Format(decimal value) => "$" + value.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
}
public interface IOrderTotalCalculator
{
    OrderTotals Calculate(IEnumerable<(decimal UnitPrice, int Quantity)> lines, ShippingMethod method);
}
public sealed class OrderTotalCalculator(IOptions<StoreOptions> options) : IOrderTotalCalculator
{
    public OrderTotals Calculate(IEnumerable<(decimal UnitPrice, int Quantity)> lines, ShippingMethod method)
    {
        if (!Enum.IsDefined(method)) throw new StoreException("Invalid shipping method.");
        var items = lines.ToList();
        if (items.Count == 0) return new(0, 0, 0, 0);
        if (items.Any(x => x.UnitPrice < 0 || x.Quantity is < 1 or > 99))
            throw new StoreException("Invalid item price or quantity.");
        var settings = options.Value;
        var subtotal = Money.Round(items.Sum(x => x.UnitPrice * x.Quantity));
        var shipping = method == ShippingMethod.Express ? settings.ExpressShipping
            : subtotal >= settings.FreeShippingThreshold ? 0 : settings.StandardShipping;
        var tax = Money.Round(subtotal * settings.TaxRate);
        return new(subtotal, Money.Round(shipping), tax, Money.Round(subtotal + shipping + tax));
    }
}
public static class CartRules
{
    public static int ValidateQuantity(int quantity, int availableStock, bool active)
    {
        if (!active) throw new StoreException("This product is no longer available.");
        if (quantity is < 1 or > 99) throw new StoreException("Choose a quantity from 1 to 99.");
        if (quantity > availableStock) throw new StoreException($"Only {Math.Max(0, availableStock)} item(s) currently available.");
        return quantity;
    }
    public static int MergeQuantity(int existing, int incoming, int availableStock)
        => Math.Clamp(existing + incoming, 0, Math.Min(99, Math.Max(0, availableStock)));
}
