namespace PaymentProcessor.Application.Models;

public sealed record PaymentRequest(
    decimal Amount,
    string Currency,
    string MerchantId,
    string PaymentReference);
