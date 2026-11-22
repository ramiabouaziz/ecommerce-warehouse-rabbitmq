namespace OnlineStore.Web.ViewModels;
public sealed class CatalogQuery
{
    [StringLength(100)] public string? Q { get; set; }
    public string? Category { get; set; }
    public string? Brand { get; set; }
    [Range(0, 1000000)] public decimal? MinPrice { get; set; }
    [Range(0, 1000000)] public decimal? MaxPrice { get; set; }
    public bool InStock { get; set; }
    public string Sort { get; set; } = "featured";
    public int Page { get; set; } = 1;
}
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
}
public sealed record CatalogVm(CatalogQuery Query, PagedResult<Product> Products, IReadOnlyList<Category> Categories, IReadOnlyList<string> Brands);
public sealed record HomeVm(IReadOnlyList<Product> Featured, IReadOnlyList<Product> NewArrivals, IReadOnlyList<Product> BestSellers, IReadOnlyList<Category> Categories);
public sealed record ProductDetailsVm(Product Product, IReadOnlyList<Product> Related, bool IsWishlisted);
public sealed record CartLineVm(Guid ProductId, string Name, string Slug, string ImageUrl, decimal UnitPrice, int Quantity, int AvailableStock, bool IsActive)
{
    public decimal Total => Money.Round(UnitPrice * Quantity);
    public bool IsAvailable => IsActive && Quantity <= AvailableStock;
}
public sealed record OrderTotals(decimal Subtotal, decimal Shipping, decimal Tax, decimal Total);
public sealed record CartVm(IReadOnlyList<CartLineVm> Lines, OrderTotals Totals)
{
    public int Count => Lines.Sum(x => x.Quantity);
    public bool CanCheckout => Lines.Count > 0 && Lines.All(x => x.IsAvailable);
}
public sealed class CartChangeVm
{
    public Guid ProductId { get; set; }
    [Range(1, 99)] public int Quantity { get; set; } = 1;
    public string? ReturnUrl { get; set; }
}
public sealed class CheckoutVm : IValidatableObject
{
    public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
    public Guid? AddressId { get; set; }
    // Inline shipping fields are conditionally required only when no saved address is selected.
    [StringLength(120)] public string Recipient { get; set; } = "";
    [StringLength(30)] public string Phone { get; set; } = "";
    [StringLength(200)] public string Line1 { get; set; } = "";
    [StringLength(200)] public string? Line2 { get; set; }
    [StringLength(80)] public string City { get; set; } = "";
    [StringLength(80)] public string Region { get; set; } = "";
    [StringLength(20)] public string PostalCode { get; set; } = "";
    [StringLength(80)] public string Country { get; set; } = "Lebanon";
    public bool SaveAddress { get; set; }
    public ShippingMethod ShippingMethod { get; set; }
    [StringLength(500)] public string? Note { get; set; }
    public PaymentInput Payment { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public CartVm Cart { get; set; } = new([], new(0, 0, 0, 0));
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public IReadOnlyList<Address> Addresses { get; set; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IdempotencyKey == Guid.Empty) yield return new("Refresh checkout and try again.", [nameof(IdempotencyKey)]);
        if (!Enum.IsDefined(ShippingMethod)) yield return new("Choose a shipping method.", [nameof(ShippingMethod)]);
        if (!AddressId.HasValue)
        {
            foreach (var (value, name) in new[] { (Recipient, nameof(Recipient)), (Phone, nameof(Phone)), (Line1, nameof(Line1)), (City, nameof(City)), (Region, nameof(Region)), (Country, nameof(Country)) })
                if (string.IsNullOrWhiteSpace(value)) yield return new("This field is required for a new address.", [name]);
            if (!string.IsNullOrWhiteSpace(Phone) && !new PhoneAttribute().IsValid(Phone))
                yield return new("Enter a valid shipping phone number.", [nameof(Phone)]);
        }
    }
}
public sealed class PaymentInput
{
    [Required, StringLength(120), Display(Name = "Name on test card")] public string CardholderName { get; set; } = "";
    [Required, StringLength(24), Display(Name = "Test card number")] public string CardNumber { get; set; } = "";
    [Range(1, 12), Display(Name = "Expiry month")] public int ExpiryMonth { get; set; }
    [Range(2026, 2100), Display(Name = "Expiry year")] public int ExpiryYear { get; set; }
    [Required, RegularExpression(@"^\d{3,4}$"), Display(Name = "Test security code")] public string Cvv { get; set; } = "";
}
public sealed class RetryPaymentVm
{
    public Guid OrderId { get; set; }
    public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
    public PaymentInput Payment { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public Order Order { get; set; } = null!;
}
public sealed record OrderListVm(PagedResult<Order> Orders, string? Status);
public sealed record ErrorVm(int Code, string Title, string Message, string? RequestId = null);
public sealed record SimulatorVm(IReadOnlyList<Order> Orders, int PendingMessages);
public sealed class SimulateStatusVm
{
    public Guid OrderId { get; set; }
    [Required] public string Status { get; set; } = "Accepted";
    [StringLength(500)] public string? Reason { get; set; }
    [StringLength(100)] public string? TrackingNumber { get; set; }
}
