using PaymentProcessor.Domain.Enums;

namespace PaymentProcessor.Application.Models;

public sealed record PaymentResponse(
    Guid Id,
    decimal Amount,
    string Currency,
    string MerchantId,
    string PaymentReference,
    PaymentStatus Status,
    string? FailureReason,
    int AttemptCount);
