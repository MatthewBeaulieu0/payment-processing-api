namespace PaymentProcessor.Application.Contracts;

public interface IRetryDelay
{
    Task DelayAsync(int retryNumber, CancellationToken cancellationToken);
}
