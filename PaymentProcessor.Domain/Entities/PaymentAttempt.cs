using PaymentProcessor.Domain.Enums;

namespace PaymentProcessor.Domain.Entities;

public sealed class PaymentAttempt
{
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Guid PaymentId { get; private init; }
    public int AttemptNumber { get; private init; }
    public GatewayOutcome Outcome { get; private init; }
    public string? ErrorMessage { get; private init; }
    public DateTimeOffset AttemptedAt { get; private init; } = DateTimeOffset.UtcNow;

    private PaymentAttempt()
    {
    }

    internal PaymentAttempt(Guid paymentId, int attemptNumber, GatewayOutcome outcome, string? errorMessage)
    {
        PaymentId = paymentId;
        AttemptNumber = attemptNumber;
        Outcome = outcome;
        ErrorMessage = errorMessage;
    }
}
