namespace PaymentProcessor.Domain.Entities;

public sealed class Merchant
{
    public string Id { get; private init; } = string.Empty;
    public string Name { get; private init; } = string.Empty;

    private Merchant()
    {
    }

    public Merchant(string id, string name)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A merchant ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A merchant name is required.", nameof(name));
        }

        Id = id.Trim();
        Name = name.Trim();
    }
}
