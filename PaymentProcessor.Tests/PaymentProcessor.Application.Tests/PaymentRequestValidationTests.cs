using System.ComponentModel.DataAnnotations;
using PaymentProcessor.Application.Models;

namespace PaymentProcessor.Application.Tests;

public sealed class PaymentRequestValidationTests
{
    [Theory]
    [InlineData(0, "CAD", "M123", "INV-001")]
    [InlineData(-1, "CAD", "M123", "INV-001")]
    [InlineData(1.001, "CAD", "M123", "INV-001")]
    [InlineData(1, "C", "M123", "INV-001")]
    [InlineData(1, "C1D", "M123", "INV-001")]
    [InlineData(1, "CAD", "", "INV-001")]
    [InlineData(1, "CAD", "M123", "")]
    public void Validate_WhenRequestIsInvalid_ReturnsValidationErrors(
        decimal amount,
        string currency,
        string merchantId,
        string paymentReference)
    {
        var request = new PaymentRequest(amount, currency, merchantId, paymentReference);

        var results = Validate(request);

        Assert.NotEmpty(results);
    }

    [Fact]
    public void Validate_WhenRequestIsValid_ReturnsNoErrors()
    {
        var request = new PaymentRequest(100.50m, "cad", "M123", "INV-001");

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void Validate_WhenTextFieldExceedsDatabaseLimit_ReturnsValidationError()
    {
        var request = new PaymentRequest(100.50m, "CAD", new string('M', 101), "INV-001");

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(request.MerchantId)));
    }

    private static List<ValidationResult> Validate(PaymentRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, true);
        return results;
    }
}
