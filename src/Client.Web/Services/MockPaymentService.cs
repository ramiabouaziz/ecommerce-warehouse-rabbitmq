using System.Security.Cryptography;
using System.Text;
namespace OnlineStore.Web.Services;
public sealed record PaymentDecision(bool Succeeded, string TransactionId, string Last4, string Brand, string? FailureReason);
public interface IPaymentService
{
    Task<PaymentDecision> ChargeAsync(PaymentInput input, decimal amount, Guid idempotencyKey, CancellationToken ct = default);
    Task<string> RefundAsync(string transactionId, decimal amount, Guid orderId, CancellationToken ct = default);
}
/// <summary>Local deterministic simulator. NEVER use a real card. No money leaves this application.</summary>
public sealed class MockPaymentService(TimeProvider clock) : IPaymentService
{
    public const string SuccessCard = "4242424242424242";
    public const string DeclinedCard = "4000000000000002";
    public const string InsufficientCard = "4000000000009995";
    public Task<PaymentDecision> ChargeAsync(PaymentInput input, decimal amount, Guid idempotencyKey, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (idempotencyKey == Guid.Empty || amount < 0) throw new StoreException("Invalid payment request.");
        var number = new string(input.CardNumber.Where(c => c != ' ' && c != '-').ToArray());
        if (!Luhn(number)) throw new StoreException("Enter a valid test card number.");
        if (number != SuccessCard && number != DeclinedCard && number != InsufficientCard)
            throw new StoreException("This is a demo gateway. Use one of the three listed test cards; never enter a real card.");
        var now = clock.GetUtcNow();
        if (input.ExpiryMonth is < 1 or > 12 || input.ExpiryYear < now.Year ||
            (input.ExpiryYear == now.Year && input.ExpiryMonth < now.Month)) throw new StoreException("The test card expiry must be in the future.");
        if (string.IsNullOrWhiteSpace(input.CardholderName) || input.Cvv.Length is < 3 or > 4 || !input.Cvv.All(char.IsAsciiDigit))
            throw new StoreException("Complete the test cardholder and security code fields.");
        var reason = number == DeclinedCard ? "The test bank declined this payment."
            : number == InsufficientCard ? "Insufficient test funds. Please try the success card." : null;
        return Task.FromResult(new PaymentDecision(reason is null, "mock_" + idempotencyKey.ToString("N"), number[^4..], "Visa (test)", reason));
    }
    public Task<string> RefundAsync(string transactionId, decimal amount, Guid orderId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!transactionId.StartsWith("mock_", StringComparison.Ordinal) || amount < 0) throw new StoreException("Unknown mock payment.");
        return Task.FromResult("refund_" + orderId.ToString("N"));
    }
    public static bool Luhn(string number)
    {
        if (number.Length is < 13 or > 19 || !number.All(char.IsAsciiDigit)) return false;
        var sum = 0; var doubleDigit = false;
        for (var i = number.Length - 1; i >= 0; i--)
        {
            var digit = number[i] - '0';
            if (doubleDigit) { digit *= 2; if (digit > 9) digit -= 9; }
            sum += digit; doubleDigit = !doubleDigit;
        }
        return sum % 10 == 0;
    }
}
