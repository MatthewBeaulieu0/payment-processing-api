using PaymentProcessor.Domain.Enums;
using PaymentProcessor.Domain.ValueObjects;

namespace PaymentProcessor.Domain.Entities;

public sealed class Payment
{
    private readonly List<PaymentAttempt> _attempts = [];

    public Guid Id { get; private init; } = Guid.NewGuid();
    public decimal Amount { get; private init; }
    public string Currency { get; private init; } = string.Empty;
    public string MerchantId { get; private init; } = string.Empty;
    public string PaymentReference { get; private init; } = string.Empty;
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; private set; }
    public IReadOnlyCollection<PaymentAttempt> Attempts => _attempts.AsReadOnly();

    private Payment()
    {
    }

    public Payment(Money money, string merchantId, string paymentReference)
    {
        if (string.IsNullOrWhiteSpace(merchantId))
        {
            throw new ArgumentException("A merchant ID is required.", nameof(merchantId));
        }

        if (merchantId.Trim().Length > 100)
        {
            throw new ArgumentException("Merchant ID must not exceed 100 characters.", nameof(merchantId));
        }

        if (string.IsNullOrWhiteSpace(paymentReference))
        {
            throw new ArgumentException("A payment reference is required.", nameof(paymentReference));
        }

        if (paymentReference.Trim().Length > 100)
        {
            throw new ArgumentException("Payment reference must not exceed 100 characters.", nameof(paymentReference));
        }

        Amount = money.Amount;
        Currency = money.Currency;
        MerchantId = merchantId.Trim();
        PaymentReference = paymentReference.Trim();
    }

    public PaymentAttempt RecordAttempt(int attemptNumber, GatewayOutcome outcome, string? errorMessage = null)
    {
        var attempt = new PaymentAttempt(Id, attemptNumber, outcome, errorMessage);
        _attempts.Add(attempt);

        switch (outcome)
        {
            case GatewayOutcome.Success:
                Status = PaymentStatus.Completed;
                FailureReason = null;
                CompletedAt = DateTimeOffset.UtcNow;
                break;
            case GatewayOutcome.Failure:
                Status = PaymentStatus.Failed;
                FailureReason = errorMessage ?? "The payment gateway rejected the payment.";
                CompletedAt = DateTimeOffset.UtcNow;
                break;
            case GatewayOutcome.Timeout:
                FailureReason = errorMessage ?? "The payment gateway timed out.";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unsupported gateway outcome.");
        }

        return attempt;
    }
}
