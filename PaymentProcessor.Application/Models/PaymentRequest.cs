using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace PaymentProcessor.Application.Models;

public sealed record PaymentRequest(
    decimal Amount,
    [property: DefaultValue("CAD")]
    string Currency,
    [property: DefaultValue("M001")]
    string MerchantId,
    [property: DefaultValue("INV-001")]
    string PaymentReference) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Amount <= 0)
        {
            yield return new ValidationResult(
                "The payment amount must be greater than zero.",
                [nameof(Amount)]);
        }

        if (Amount > 9999999999999999.99m)
        {
            yield return new ValidationResult(
                "The payment amount exceeds the supported precision.",
                [nameof(Amount)]);
        }

        if (decimal.Round(Amount, 2) != Amount)
        {
            yield return new ValidationResult(
                "The payment amount may have no more than two decimal places.",
                [nameof(Amount)]);
        }

        if (string.IsNullOrWhiteSpace(Currency) ||
            Currency.Trim().Length != 3 ||
            !Currency.Trim().All(char.IsLetter))
        {
            yield return new ValidationResult(
                "Currency must be a three-letter ISO currency code.",
                [nameof(Currency)]);
        }

        if (string.IsNullOrWhiteSpace(MerchantId))
        {
            yield return new ValidationResult(
                "A merchant ID is required.",
                [nameof(MerchantId)]);
        }
        else if (MerchantId.Trim().Length > 100)
        {
            yield return new ValidationResult(
                "Merchant ID must not exceed 100 characters.",
                [nameof(MerchantId)]);
        }

        if (string.IsNullOrWhiteSpace(PaymentReference))
        {
            yield return new ValidationResult(
                "A payment reference is required.",
                [nameof(PaymentReference)]);
        }
        else if (PaymentReference.Trim().Length > 100)
        {
            yield return new ValidationResult(
                "Payment reference must not exceed 100 characters.",
                [nameof(PaymentReference)]);
        }
    }
}
