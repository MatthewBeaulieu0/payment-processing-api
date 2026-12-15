using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Infrastructure.Persistence;

public sealed class EfPaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken) =>
        dbContext.Payments
            .Include(x => x.Attempts)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.PaymentReference == paymentReference.Trim(), cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken)
    {
        await dbContext.Payments.AddAsync(payment, cancellationToken);
    }

    public async Task AddAttemptAsync(PaymentAttempt attempt, CancellationToken cancellationToken)
    {
        await dbContext.PaymentAttempts.AddAsync(attempt, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
