namespace PaymentProcessor.Domain.ValueObjects;

public sealed record Money
{
    private const int MaximumDecimalPlaces = 2;
    private const decimal MaximumAmount = 9999999999999999.99m;

    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(decimal amount, string currency)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The payment amount must be greater than zero.");
        }

        if (amount > MaximumAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The payment amount exceeds the supported precision.");
        }

        if (decimal.Round(amount, MaximumDecimalPlaces) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The payment amount may have no more than two decimal places.");
        }

        var normalizedCurrency = currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedCurrency) ||
            normalizedCurrency.Length != 3 ||
            !normalizedCurrency.All(char.IsLetter))
        {
            throw new ArgumentException("Currency must be a three-letter ISO currency code.", nameof(currency));
        }

        return new Money(amount, normalizedCurrency);
    }
}
