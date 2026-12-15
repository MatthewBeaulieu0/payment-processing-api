using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Application.Contracts;

public interface IPaymentRepository
{
    Task<bool> MerchantExistsAsync(string merchantId, CancellationToken cancellationToken);
    Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken);
    Task<(Payment Payment, bool WasCreated)> GetOrAddAsync(
        Payment payment,
        CancellationToken cancellationToken);
    Task AddAttemptAsync(PaymentAttempt attempt, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
