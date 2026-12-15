using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Domain.Enums;

namespace PaymentProcessor.Infrastructure.Gateways;

public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    public Task<GatewayOutcome> ProcessAsync(
        Guid paymentId,
        decimal amount,
        string currency,
        string merchantId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var randomValue = Random.Shared.Next(100);
        var outcome = randomValue switch
        {
            < 70 => GatewayOutcome.Success,
            < 90 => GatewayOutcome.Failure,
            _ => GatewayOutcome.Timeout
        };

        return Task.FromResult(outcome);
    }
}
