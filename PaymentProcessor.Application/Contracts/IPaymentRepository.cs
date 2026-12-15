using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Application.Contracts;

public interface IPaymentRepository
{
    Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken);
    Task AddAsync(Payment payment, CancellationToken cancellationToken);
    Task AddAttemptAsync(PaymentAttempt attempt, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
