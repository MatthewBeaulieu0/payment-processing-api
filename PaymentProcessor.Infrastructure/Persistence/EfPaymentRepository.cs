using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Infrastructure.Persistence;

public sealed class EfPaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    private const int SqliteConstraint = 19;

    public Task<bool> MerchantExistsAsync(string merchantId, CancellationToken cancellationToken) =>
        dbContext.Merchants.AnyAsync(
            x => x.Id == merchantId.Trim(),
            cancellationToken);

    public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken) =>
        dbContext.Payments
            .Include(x => x.Attempts)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.PaymentReference == paymentReference.Trim(), cancellationToken);

    public async Task<(Payment Payment, bool WasCreated)> GetOrAddAsync(
        Payment payment,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.Payments.AddAsync(payment, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return (payment, true);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException sqliteException &&
            sqliteException.SqliteErrorCode == SqliteConstraint &&
            sqliteException.Message.Contains(
                "UNIQUE constraint failed: Payments.PaymentReference",
                StringComparison.Ordinal))
        {
            dbContext.ChangeTracker.Clear();

            var existingPayment = await GetByReferenceAsync(
                payment.PaymentReference,
                cancellationToken);

            if (existingPayment is null)
            {
                throw;
            }

            return (existingPayment, false);
        }
    }

    public async Task AddAttemptAsync(PaymentAttempt attempt, CancellationToken cancellationToken)
    {
        await dbContext.PaymentAttempts.AddAsync(attempt, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
