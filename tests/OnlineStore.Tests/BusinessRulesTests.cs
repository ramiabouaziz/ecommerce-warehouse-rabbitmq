using Microsoft.Extensions.Options;
using OnlineStore.Web.Domain;
using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;
namespace OnlineStore.Tests;

public sealed class BusinessRulesTests
{
    private static OrderTotalCalculator Calculator() => new(Options.Create(new StoreOptions()));
    [Fact] public void Empty_bag_has_no_shipping_or_tax()
        => Assert.Equal(new OrderTotals(0, 0, 0, 0), Calculator().Calculate([], ShippingMethod.Standard));
    [Fact] public void Standard_shipping_and_tax_use_server_prices()
        => Assert.Equal(new OrderTotals(58, 6, 2.90m, 66.90m), Calculator().Calculate([(29m, 2)], ShippingMethod.Standard));
    [Fact] public void Free_shipping_starts_at_threshold()
        => Assert.Equal(new OrderTotals(100, 0, 5, 105), Calculator().Calculate([(50m, 2)], ShippingMethod.Standard));
    [Fact] public void Express_shipping_is_not_made_free_by_threshold()
        => Assert.Equal(new OrderTotals(100, 12, 5, 117), Calculator().Calculate([(100m, 1)], ShippingMethod.Express));
    [Fact] public void Money_rounds_half_away_from_zero() => Assert.Equal(1.01m, Money.Round(1.005m));
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(100)]
    public void Cart_rejects_invalid_quantity(int quantity)
        => Assert.Throws<StoreException>(() => CartRules.ValidateQuantity(quantity, 200, true));
    [Fact] public void Cart_rejects_unavailable_stock() => Assert.Throws<StoreException>(() => CartRules.ValidateQuantity(3, 2, true));
    [Fact] public void Cart_rejects_inactive_product() => Assert.Throws<StoreException>(() => CartRules.ValidateQuantity(1, 10, false));
    [Fact] public void Guest_merge_clamps_to_current_stock() => Assert.Equal(5, CartRules.MergeQuantity(4, 4, 5));
    [Fact] public void Guest_merge_caps_at_99() => Assert.Equal(99, CartRules.MergeQuantity(70, 80, 300));
    [Fact] public void Cart_accepts_available_quantity() => Assert.Equal(3, CartRules.ValidateQuantity(3, 3, true));
    [Fact] public void Negative_prices_are_rejected() => Assert.Throws<StoreException>(() => Calculator().Calculate([(-1m, 1)], ShippingMethod.Standard));
    [Theory]
    [InlineData(OrderStatus.Paid, OrderStatus.Accepted, true)]
    [InlineData(OrderStatus.PendingPayment, OrderStatus.Accepted, false)]
    [InlineData(OrderStatus.Paid, OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Packing, false)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.Packing, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.Accepted, OrderStatus.Rejected, true)]
    [InlineData(OrderStatus.Paid, OrderStatus.Paid, false)]
    public void Warehouse_transition_rules_are_explicit(OrderStatus from, OrderStatus to, bool allowed)
        => Assert.Equal(allowed, OrderStateRules.CanReceive(from, to));
    [Fact] public void Pending_cancellation_cannot_be_requested_twice()
        => Assert.False(OrderStateRules.CanCancel(new Order { Status = OrderStatus.Paid, CancellationRequested = true }));
    [Fact] public void Packed_order_cannot_be_cancelled()
        => Assert.False(OrderStateRules.CanCancel(new Order { Status = OrderStatus.Packing }));
    [Fact] public void Saved_shipping_address_does_not_require_disabled_inline_fields()
    {
        var model = new OnlineStore.Web.ViewModels.CheckoutVm { AddressId = Guid.NewGuid() };
        Assert.Empty(model.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(model)));
    }
    [Fact] public void New_shipping_address_checks_phone_format()
    {
        var model = new OnlineStore.Web.ViewModels.CheckoutVm
        { Recipient = "Demo", Phone = "not-a-phone", Line1 = "Demo Street", City = "Beirut", Region = "Beirut", Country = "Lebanon" };
        var errors = model.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(model));
        Assert.Contains(errors, x => x.MemberNames.Contains("Phone"));
    }

}
