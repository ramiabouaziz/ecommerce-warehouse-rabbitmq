using OnlineStore.Web.Services;
using OnlineStore.Web.ViewModels;
namespace OnlineStore.Tests;
public sealed class PaymentTests
{
    private readonly MockPaymentService gateway = new(TimeProvider.System);
    private static PaymentInput Input(string number) => new() { CardNumber = number, CardholderName = "Demo Customer", ExpiryMonth = 12, ExpiryYear = 2099, Cvv = "123" };
    [Theory] [InlineData(MockPaymentService.SuccessCard)] [InlineData(MockPaymentService.DeclinedCard)] [InlineData(MockPaymentService.InsufficientCard)]
    public void Documented_cards_pass_Luhn(string number) => Assert.True(MockPaymentService.Luhn(number));
    [Theory] [InlineData("4242424242424241")] [InlineData("abcd")] [InlineData("")]
    public void Invalid_card_numbers_fail_Luhn(string number) => Assert.False(MockPaymentService.Luhn(number));
    [Fact] public async Task Success_stores_only_last_four_and_reference()
    {
        var result = await gateway.ChargeAsync(Input(MockPaymentService.SuccessCard), 50, Guid.NewGuid(), TestContext.Current.CancellationToken);
        Assert.True(result.Succeeded); Assert.Equal("4242", result.Last4); Assert.StartsWith("mock_", result.TransactionId);
        Assert.DoesNotContain(MockPaymentService.SuccessCard, result.ToString());
    }
    [Theory] [InlineData(MockPaymentService.DeclinedCard)] [InlineData(MockPaymentService.InsufficientCard)]
    public async Task Failure_is_a_result_not_an_unhandled_exception(string card)
    { var result = await gateway.ChargeAsync(Input(card), 50, Guid.NewGuid(), TestContext.Current.CancellationToken); Assert.False(result.Succeeded); Assert.NotNull(result.FailureReason); }
    [Fact] public async Task Same_idempotency_key_produces_same_mock_transaction()
    { var key = Guid.NewGuid(); Assert.Equal(await gateway.ChargeAsync(Input(MockPaymentService.SuccessCard), 50, key, TestContext.Current.CancellationToken), await gateway.ChargeAsync(Input(MockPaymentService.SuccessCard), 50, key, TestContext.Current.CancellationToken)); }
    [Fact] public async Task Expired_card_is_rejected()
    { var input = Input(MockPaymentService.SuccessCard); input.ExpiryYear = 2020; await Assert.ThrowsAsync<StoreException>(() => gateway.ChargeAsync(input, 50, Guid.NewGuid(), TestContext.Current.CancellationToken)); }
    [Fact] public async Task Refund_reference_is_deterministic()
    { var id = Guid.NewGuid(); Assert.Equal(await gateway.RefundAsync("mock_test", 50, id, TestContext.Current.CancellationToken), await gateway.RefundAsync("mock_test", 50, id, TestContext.Current.CancellationToken)); }
}
