using PaymentProcessor.Application.Contracts;

namespace PaymentProcessor.Infrastructure.Gateways;

public sealed class ExponentialRetryDelay : IRetryDelay
{
    public Task DelayAsync(int retryNumber, CancellationToken cancellationToken)
    {
        var delay = TimeSpan.FromMilliseconds(100 * Math.Pow(2, retryNumber - 1));
        return Task.Delay(delay, cancellationToken);
    }
}
